using AzurLaneModManager.Databases;
using AzurLaneModManager.Tests.Support.Catalogs;
using AzurLaneModManager.Tests.Support;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.Mods.Data.Tests;

public sealed class ModCatalogDatabaseTests
{
    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(30);

    // The tables and columns a migration may drop, as DatabaseMigrations.GetDroppedTablesAndColumns describes them; one goes in only once it is checked that
    //  nothing still needed is lost with it.
    // Mods no longer have tags (user, 2026-11-14).
    private static readonly HashSet<string> ApprovedDrops = new HashSet<string>
    {
        "20261114175719_RemoveModTags: column Mods.Tags",
        "20261114175719_RemoveModTags: column ModDrafts.Tags"
    };

    [Fact]
    public async Task InitializesAFreshDatabaseSafelyUnderConcurrentFirstUse()
    {
        for (int iteration = 0; iteration < 10; iteration++)
            await RunOneIterationAsync();

        static async Task RunOneIterationAsync()
        {
            await using ModCatalogFixture fixture = new ModCatalogFixture();
            const int callerCount = 24;
            const int upsertCount = callerCount / 3;
            ManualResetEventSlim releaseGate = new ManualResetEventSlim();
            CancellationToken cancellationToken = TestContext.Current.CancellationToken;
            IEnumerable<Task> callerTasks =
                from callerIndex in Enumerable.Range(0, callerCount)
                select Task.Run(() => CallAfterTheGateAsync(callerIndex), cancellationToken);
            Task[] tasks = callerTasks.ToArray();

            releaseGate.Set();
            await Task.WhenAll(tasks).WaitAsync(WaitTimeout, cancellationToken);

            int modCount = await fixture.ModCatalogStore.CountModsAsync(cancellationToken);
            Assert.Equal(upsertCount, modCount);

            Assert.Empty(await DatabaseMigrations.GetPendingMigrationsAsync<ModCatalogDbContext>(fixture.DatabasePath, cancellationToken));

            // A third of the callers read the list, a third count, and a third add a mod.
            async Task CallAfterTheGateAsync(int callerIndex)
            {
                releaseGate.Wait(cancellationToken);

                int role = callerIndex % 3;
                if (role == 0)
                    await fixture.ModCatalogStore.GetModsAsync(cancellationToken);
                else if (role == 1)
                    await fixture.ModCatalogStore.CountModsAsync(cancellationToken);
                else
                    await fixture.ModCatalogStore.UpsertModAsync(BuildMod($"Mod {callerIndex}"), cancellationToken);
            }
        }
    }

    [Fact]
    public async Task FailsAllConcurrentCallersWhenTheSchemaCannotBeUsedAndReleasesTheLockAfterwards()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await CreateOldSchemaDatabaseAsync(fixture.DatabasePath, cancellationToken);
        const int callerCount = 12;
        ManualResetEventSlim releaseGate = new ManualResetEventSlim();
        IEnumerable<Task<Exception?>> callerTasks =
            from callerIndex in Enumerable.Range(0, callerCount)
            select Task.Run(CountAfterTheGateAsync, cancellationToken);
        Task<Exception?>[] tasks = callerTasks.ToArray();

        releaseGate.Set();
        Exception?[] results = await Task.WhenAll(tasks).WaitAsync(WaitTimeout, cancellationToken);

        Assert.All(results, exception => Assert.Equal(DatabaseRefusal.OlderThanMigrations, Assert.IsType<DatabaseRefusedException>(exception).Refusal));

        Exception? laterException = await Record.ExceptionAsync(CountAsync)
            .AsTask()
            .WaitAsync(WaitTimeout, cancellationToken);
        Assert.Equal(DatabaseRefusal.OlderThanMigrations, Assert.IsType<DatabaseRefusedException>(laterException).Refusal);

        async Task<Exception?> CountAfterTheGateAsync()
        {
            releaseGate.Wait(cancellationToken);

            return await Record.ExceptionAsync(CountAsync);
        }

        Task<int> CountAsync() =>
            fixture.ModCatalogStore.CountModsAsync(cancellationToken);
    }

    // Every catalog of the last version before the migrations, the Api's and the phone's, keeps its mods and the phone's install state.
    [Fact]
    public async Task AdoptsACatalogCreatedBeforeMigrationsWithItsMods()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await DatabaseMigrations.CreateBeforeMigrationsAsync<ModCatalogDbContext>(fixture.DatabasePath, DatabaseSchemas.ModCatalog, cancellationToken);
        await ExecuteAsync(fixture.DatabasePath, $"INSERT INTO Mods VALUES ('{Guid.NewGuid()}', '2026-11-06 12:00:00', 0, 0, '2026-11-06 12:00:00', 1, 0.5, 0.5, 1, 1, 'Existing mod', '', '[]', NULL, 'Skin', NULL, '[]', '[]');", cancellationToken);

        int modCount = await fixture.ModCatalogStore.CountModsAsync(cancellationToken);

        Assert.Equal(1, modCount);
        Assert.Empty(await DatabaseMigrations.GetPendingMigrationsAsync<ModCatalogDbContext>(fixture.DatabasePath, cancellationToken));
    }

    // The category of a painting of a character that is not a ship was called "story-painting" before.
    [Fact]
    public async Task TurnsStoryPaintingsIntoCharacterPaintings()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await DatabaseMigrations.CreateBeforeMigrationsAsync<ModCatalogDbContext>(fixture.DatabasePath, DatabaseSchemas.ModCatalog, cancellationToken);
        await ExecuteAsync(fixture.DatabasePath, $"INSERT INTO Mods VALUES ('{Guid.NewGuid()}', '2026-11-06 12:00:00', 0, 0, '2026-11-06 12:00:00', 1, 0.5, 0.5, 1, 1, 'Painting', '', '[]', NULL, 'story-painting', 'static', '[]', '[]');", cancellationToken);
        await ExecuteAsync(fixture.DatabasePath, $"INSERT INTO Mods VALUES ('{Guid.NewGuid()}', '2026-11-06 12:00:00', 0, 0, '2026-11-06 12:00:00', 1, 0.5, 0.5, 1, 1, 'Skin', '', '[]', NULL, 'skin', 'static', '[]', '[]');", cancellationToken);
        await ExecuteAsync(fixture.DatabasePath, $"INSERT INTO ModDrafts VALUES ('{Guid.NewGuid()}', '2026-11-06 12:00:00', 0, 0, 0, 0, '2026-11-06 12:00:00', 0.5, 0.5, 1, 1, 'Painting', '', '[]', NULL, 'story-painting', 'static', '[]', '[]');", cancellationToken);

        await fixture.ModCatalogStore.CountModsAsync(cancellationToken);

        Assert.Equal(1, await ReadNumberAsync(fixture.DatabasePath, $"SELECT COUNT(*) FROM Mods WHERE Category = '{ModConstants.Categories.CharacterPainting}'", cancellationToken));
        Assert.Equal(1, await ReadNumberAsync(fixture.DatabasePath, $"SELECT COUNT(*) FROM Mods WHERE Category = '{ModConstants.Categories.Skin}'", cancellationToken));
        Assert.Equal(1, await ReadNumberAsync(fixture.DatabasePath, $"SELECT COUNT(*) FROM ModDrafts WHERE Category = '{ModConstants.Categories.CharacterPainting}'", cancellationToken));
    }

    // The ids were called the ship ids before, when a mod could only be for ships.
    [Fact]
    public async Task KeepsTheShipsOfModsAsTheirShipsOrCharacters()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await DatabaseMigrations.CreateBeforeMigrationsAsync<ModCatalogDbContext>(fixture.DatabasePath, DatabaseSchemas.ModCatalog, cancellationToken);
        await ExecuteAsync(fixture.DatabasePath, $"INSERT INTO Mods VALUES ('{Guid.NewGuid()}', '2026-11-06 12:00:00', 0, 0, '2026-11-06 12:00:00', 1, 0.5, 0.5, 1, 1, 'Takao', '', '[]', NULL, 'skin', 'static', '[30311]', '[]');", cancellationToken);
        await ExecuteAsync(fixture.DatabasePath, $"INSERT INTO ModDrafts VALUES ('{Guid.NewGuid()}', '2026-11-06 12:00:00', 0, 0, 0, 0, '2026-11-06 12:00:00', 0.5, 0.5, 1, 1, 'Atago', '', '[]', NULL, 'skin', 'static', '[30312]', '[]');", cancellationToken);

        IReadOnlyList<Mod> mods = await fixture.ModCatalogStore.GetModsAsync(cancellationToken);

        Assert.Equal([30311], Assert.Single(mods).ShipOrCharacterIds);
        Assert.Equal(1, await ReadNumberAsync(fixture.DatabasePath, "SELECT COUNT(*) FROM ModDrafts WHERE ShipOrCharacterIds = '[30312]'", cancellationToken));
    }

    // A migration that is cut off halfway, or one that loses data, can be undone by putting the copy back.
    [Fact]
    public async Task BacksUpACatalogAsItWasBeforeMigratingIt()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await DatabaseMigrations.CreateBeforeMigrationsAsync<ModCatalogDbContext>(fixture.DatabasePath, DatabaseSchemas.ModCatalog, cancellationToken);
        await ExecuteAsync(fixture.DatabasePath, $"INSERT INTO Mods VALUES ('{Guid.NewGuid()}', '2026-11-06 12:00:00', 0, 0, '2026-11-06 12:00:00', 1, 0.5, 0.5, 1, 1, 'Existing mod', '', '[]', NULL, 'Skin', NULL, '[]', '[]');", cancellationToken);

        await fixture.ModCatalogStore.CountModsAsync(cancellationToken);

        string backupPath = fixture.DatabasePath + ".bak";
        Assert.True(File.Exists(backupPath));
        Assert.Equal(1, await ReadNumberAsync(backupPath, "SELECT COUNT(*) FROM Mods", cancellationToken));
        Assert.Equal(0, await ReadNumberAsync(backupPath, "SELECT COUNT(*) FROM sqlite_master WHERE name = '__EFMigrationsHistory'", cancellationToken));
        Assert.Equal(DatabaseSchemas.ModCatalog.Version, await ReadNumberAsync(backupPath, "PRAGMA user_version", cancellationToken));
    }

    [Fact]
    public async Task MakesNoBackupOfANewCatalogOrOfOneThatIsUpToDate()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using (ServiceProvider firstRun = BuildProvider(fixture.DatabasePath))
        {
            await firstRun.GetRequiredService<ModCatalogStore>().AddModAsync(BuildMod("Existing mod"), cancellationToken);
            CatalogConnectionPool.Clear(firstRun);
        }

        await fixture.ModCatalogStore.CountModsAsync(cancellationToken);

        Assert.False(File.Exists(fixture.DatabasePath + ".bak"));
    }

    // A file a newer build migrated has tables this build does not know, so it is left as it is.
    [Fact]
    public async Task RefusesACatalogWithMigrationsThisBuildDoesNotKnow()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using (ServiceProvider firstRun = BuildProvider(fixture.DatabasePath))
        {
            await firstRun.GetRequiredService<ModCatalogStore>().AddModAsync(BuildMod("Existing mod"), cancellationToken);
            CatalogConnectionPool.Clear(firstRun);
        }

        await ExecuteAsync(fixture.DatabasePath, "INSERT INTO \"__EFMigrationsHistory\" VALUES ('99991231235959_FromANewerBuild', '99.0.0');", cancellationToken);

        Exception? exception = await Record.ExceptionAsync(() => fixture.ModCatalogStore.CountModsAsync(cancellationToken));

        Assert.Equal(DatabaseRefusal.MigratedByNewerBuild, Assert.IsType<DatabaseRefusedException>(exception).Refusal);
        Assert.Equal(1, await ReadNumberAsync(fixture.DatabasePath, "SELECT COUNT(*) FROM Mods", cancellationToken));
    }

    [Fact]
    public async Task KeepsItsModsWhenReopenedByANewProviderAfterARestart()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string databasePath = Path.Combine(directory.Path, "catalog.db");
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        // A restart closes every connection, so each provider's pool is cleared before it goes.
        await using (ServiceProvider firstProvider = BuildProvider(databasePath))
        {
            ModCatalogStore store = firstProvider.GetRequiredService<ModCatalogStore>();
            await store.AddModAsync(BuildMod("Existing mod"), cancellationToken);
            CatalogConnectionPool.Clear(firstProvider);
        }

        int modCount;
        await using (ServiceProvider secondProvider = BuildProvider(databasePath))
        {
            ModCatalogStoreSpy reopenedStore = new ModCatalogStoreSpy(secondProvider.GetRequiredService<ModCatalogDatabase>());
            modCount = await reopenedStore.CountModsAsync(cancellationToken);
            CatalogConnectionPool.Clear(secondProvider);
        }

        Assert.Equal(1, modCount);
    }

    [Fact]
    public async Task NeverTouchesAFileOfAnotherKindOfDatabase()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await ExecuteAsync(fixture.DatabasePath, $"CREATE TABLE Other (Id TEXT); INSERT INTO Other VALUES ('kept'); PRAGMA application_id = {DatabaseSchemas.FailedUploads.ApplicationId}; PRAGMA user_version = {DatabaseSchemas.FailedUploads.Version};", cancellationToken);

        Exception? exception = await Record.ExceptionAsync(() => fixture.ModCatalogStore.CountModsAsync(cancellationToken));

        Assert.Equal(DatabaseRefusal.OtherKindOfDatabase, Assert.IsType<DatabaseRefusedException>(exception).Refusal);
        Assert.Equal(1, await ReadNumberAsync(fixture.DatabasePath, "SELECT COUNT(*) FROM Other", cancellationToken));
    }

    [Fact]
    public async Task CheckSaysWhyAFileIsRefusedAndNothingForOneThatOpens()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using ModCatalogFixture refusedFixture = new ModCatalogFixture();
        await ExecuteAsync(refusedFixture.DatabasePath, $"CREATE TABLE Other (Id TEXT); PRAGMA application_id = {DatabaseSchemas.FailedUploads.ApplicationId};", cancellationToken);
        await using ModCatalogFixture usableFixture = new ModCatalogFixture();

        DatabaseRefusal? refusal = await refusedFixture.Database.CheckAsync(cancellationToken);
        DatabaseRefusal? noRefusal = await usableFixture.Database.CheckAsync(cancellationToken);

        Assert.Equal(DatabaseRefusal.OtherKindOfDatabase, refusal);
        Assert.Null(noRefusal);
    }

    [Fact]
    public async Task LoadsAModsListsWithSplitQueries()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using ModCatalogDbContext database = await fixture.Database.OpenAsync(cancellationToken);

        RelationalOptionsExtension options = RelationalOptionsExtension.Extract(database.GetService<IDbContextOptions>());

        Assert.Equal(QuerySplittingBehavior.SplitQuery, options.QuerySplittingBehavior);
    }

    [Fact]
    public async Task AReadingContextSeesTheCatalogAsAtItsFirstQueryWithoutHoldingUpAWriter()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await fixture.ModCatalogStore.AddModAsync(BuildMod("First mod"), cancellationToken);

        int countBeforeTheWrite;
        int countAfterTheWrite;
        await using (ModCatalogDbContext reading = await fixture.Database.OpenForReadingAsync(cancellationToken))
        {
            countBeforeTheWrite = await reading.Mods.CountAsync(cancellationToken);
            await fixture.ModCatalogStore.AddModAsync(BuildMod("Second mod"), cancellationToken).WaitAsync(WaitTimeout, cancellationToken);
            countAfterTheWrite = await reading.Mods.CountAsync(cancellationToken);
        }

        Assert.Equal(1, countBeforeTheWrite);
        Assert.Equal(1, countAfterTheWrite);
        Assert.Equal(2, await fixture.ModCatalogStore.CountModsAsync(cancellationToken));
    }

    [Fact]
    public void TheModelHasNoChangesWithoutAMigration() =>
        Assert.False(DatabaseMigrations.HasModelChangesWithoutAMigration<ModCatalogDbContext>(), "The catalog's model changed: add a migration (see DatabaseSchemas.ModCatalog).");

    [Fact]
    public void NoMigrationDropsATableOrAColumnThatIsNotApproved() =>
        Assert.Subset(ApprovedDrops, DatabaseMigrations.GetDroppedTablesAndColumns<ModCatalogDbContext>().ToHashSet());

    private static Mod BuildMod(string name) =>
        new Mod { Id = Guid.NewGuid(), Name = name };

    // A restart closes every connection, so each provider's pool is cleared before it goes.
    private static ServiceProvider BuildProvider(string databasePath)
    {
        ServiceCollection services = new ServiceCollection();
        services.AddModCatalog(databasePath);

        return services.BuildServiceProvider();
    }

    // A catalog of this kind, but of a version older than the last one before the migrations.
    private static Task CreateOldSchemaDatabaseAsync(string databasePath, CancellationToken cancellationToken) =>
        ExecuteAsync(databasePath, $"CREATE TABLE Mods (Id TEXT); PRAGMA application_id = {DatabaseSchemas.ModCatalog.ApplicationId}; PRAGMA user_version = 1;", cancellationToken);

    // These connections are not pooled, so nothing of them keeps the file open once they are disposed.
    private static async Task ExecuteAsync(string databasePath, string sql, CancellationToken cancellationToken)
    {
        await using SqliteConnection connection = new SqliteConnection($"Data Source={databasePath};Pooling=False");
        await connection.OpenAsync(cancellationToken);
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task<long> ReadNumberAsync(string databasePath, string sql, CancellationToken cancellationToken)
    {
        await using SqliteConnection connection = new SqliteConnection($"Data Source={databasePath};Pooling=False");
        await connection.OpenAsync(cancellationToken);
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = sql;

        return Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken));
    }
}
