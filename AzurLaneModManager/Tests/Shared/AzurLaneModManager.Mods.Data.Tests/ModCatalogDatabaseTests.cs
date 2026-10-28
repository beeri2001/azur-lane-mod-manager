using AzurLaneModManager.Databases;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Tests.Support;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.Mods.Data.Tests;

public sealed class ModCatalogDatabaseTests
{
    // The catalog's tables as DatabaseSchemas.ModCatalog's version has them; see TheTablesHaveNotChangedWithoutANewVersion.
    private const int RecordedVersion = 10;
    private const string RecordedTablesFingerprint = "241006EA9D6D2F57";

    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(30);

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

            long version = await ReadUserVersionAsync(fixture.DatabasePath, cancellationToken);
            Assert.Equal(DatabaseSchemas.ModCatalog.Version, version);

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
        await using ModCatalogFixture fixture = new ModCatalogFixture(recreateWhenSchemaChanges: false);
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

        Assert.All(results, exception => Assert.IsType<InvalidOperationException>(exception));

        Exception? laterException = await Record.ExceptionAsync(CountAsync)
            .AsTask()
            .WaitAsync(WaitTimeout, cancellationToken);
        Assert.IsType<InvalidOperationException>(laterException);

        async Task<Exception?> CountAfterTheGateAsync()
        {
            releaseGate.Wait(cancellationToken);

            return await Record.ExceptionAsync(CountAsync);
        }

        Task<int> CountAsync() =>
            fixture.ModCatalogStore.CountModsAsync(cancellationToken);
    }

    [Fact]
    public async Task RecreatesAnOutdatedDatabaseWhenAllowedTo()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture(recreateWhenSchemaChanges: true);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await CreateOldSchemaDatabaseAsync(fixture.DatabasePath, cancellationToken);

        int modCount = await fixture.ModCatalogStore.CountModsAsync(cancellationToken);

        Assert.Equal(0, modCount);

        long version = await ReadUserVersionAsync(fixture.DatabasePath, cancellationToken);
        Assert.Equal(DatabaseSchemas.ModCatalog.Version, version);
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
            ModCatalogStore reopenedStore = secondProvider.GetRequiredService<ModCatalogStore>();
            modCount = await reopenedStore.CountModsAsync(cancellationToken);
            CatalogConnectionPool.Clear(secondProvider);
        }

        Assert.Equal(1, modCount);
    }

    [Fact]
    public async Task NeverTouchesAFileOfAnotherKindOfDatabaseEvenWhenAllowedToRecreate()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture(recreateWhenSchemaChanges: true);
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await ExecuteAsync(fixture.DatabasePath, $"CREATE TABLE Other (Id TEXT); INSERT INTO Other VALUES ('kept'); PRAGMA application_id = {DatabaseSchemas.FailedUploads.ApplicationId}; PRAGMA user_version = {DatabaseSchemas.FailedUploads.Version};", cancellationToken);

        Exception? exception = await Record.ExceptionAsync(() => fixture.ModCatalogStore.CountModsAsync(cancellationToken));

        Assert.IsType<InvalidOperationException>(exception);
        Assert.Equal(1, await ReadNumberAsync(fixture.DatabasePath, "SELECT COUNT(*) FROM Other", cancellationToken));
    }

    [Fact]
    public async Task MarksACatalogMadeBeforeTheKindsWereMarkedAndKeepsItsMods()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string databasePath = Path.Combine(directory.Path, "catalog.db");
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await using (ServiceProvider firstProvider = BuildProvider(databasePath))
        {
            await firstProvider.GetRequiredService<ModCatalogStore>().AddModAsync(BuildMod("Existing mod"), cancellationToken);
            CatalogConnectionPool.Clear(firstProvider);
        }

        await ExecuteAsync(databasePath, "PRAGMA application_id = 0;", cancellationToken);

        int modCount;
        await using (ServiceProvider secondProvider = BuildProvider(databasePath))
        {
            modCount = await secondProvider.GetRequiredService<ModCatalogStore>().CountModsAsync(cancellationToken);
            CatalogConnectionPool.Clear(secondProvider);
        }

        Assert.Equal(1, modCount);
        Assert.Equal(DatabaseSchemas.ModCatalog.ApplicationId, await ReadNumberAsync(databasePath, "PRAGMA application_id", cancellationToken));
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
    public void TheTablesHaveNotChangedWithoutANewVersion()
    {
        string fingerprint = DatabaseTables.Fingerprint<ModCatalogDbContext>(options => new ModCatalogDbContext(options));

        Assert.True(fingerprint == RecordedTablesFingerprint, $"The catalog's tables changed (now {fingerprint}): raise DatabaseSchemas.ModCatalog's version, and record both here.");
        Assert.Equal(RecordedVersion, DatabaseSchemas.ModCatalog.Version);
    }

    private static Mod BuildMod(string name) =>
        new Mod { Id = Guid.NewGuid(), Name = name };

    // A restart closes every connection, so each provider's pool is cleared before it goes.
    private static ServiceProvider BuildProvider(string databasePath)
    {
        ServiceCollection services = new ServiceCollection();
        services.AddModCatalog(databasePath);

        return services.BuildServiceProvider();
    }

    // A catalog of this kind, but of an old version.
    private static Task CreateOldSchemaDatabaseAsync(string databasePath, CancellationToken cancellationToken) =>
        ExecuteAsync(databasePath, $"CREATE TABLE Mods (Id TEXT); PRAGMA application_id = {DatabaseSchemas.ModCatalog.ApplicationId}; PRAGMA user_version = 1;", cancellationToken);

    private static Task<long> ReadUserVersionAsync(string databasePath, CancellationToken cancellationToken) =>
        ReadNumberAsync(databasePath, "PRAGMA user_version", cancellationToken);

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
