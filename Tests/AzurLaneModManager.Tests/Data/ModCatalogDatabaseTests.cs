using AzurLaneModManager.Core.Mods;
using AzurLaneModManager.Data;
using AzurLaneModManager.Tests.Support;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.Tests.Data;

public sealed class ModCatalogDatabaseTests
{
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
                select RunOneCallerAsync(callerIndex);
            Task[] tasks = callerTasks.ToArray();

            releaseGate.Set();
            await Task.WhenAll(tasks).WaitAsync(TimeSpan.FromSeconds(30), cancellationToken);

            int modCount = await fixture.ModCatalogStore.CountModsAsync(cancellationToken);
            Assert.Equal(upsertCount, modCount);

            long version = await ReadUserVersionAsync(fixture.DatabasePath, cancellationToken);
            Assert.Equal(ModCatalogDatabase.SchemaVersion, version);

            Task RunOneCallerAsync(int callerIndex) =>
                Task.Run(async () =>
                {
                    releaseGate.Wait(cancellationToken);

                    int role = callerIndex % 3;
                    if (role == 0)
                        await fixture.ModCatalogStore.GetModsAsync(cancellationToken);
                    else if (role == 1)
                        await fixture.ModCatalogStore.CountModsAsync(cancellationToken);
                    else
                        await fixture.ModCatalogStore.UpsertModAsync(new Mod { Id = Guid.NewGuid(), Name = $"Mod {callerIndex}" }, cancellationToken);
                }, cancellationToken);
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
            select RunOneCallerAsync();
        Task<Exception?>[] tasks = callerTasks.ToArray();

        releaseGate.Set();
        Exception?[] results = await Task.WhenAll(tasks).WaitAsync(TimeSpan.FromSeconds(30), cancellationToken);

        Assert.All(results, exception => Assert.IsType<InvalidOperationException>(exception));

        Exception? laterException = await Record.ExceptionAsync(() => fixture.ModCatalogStore.CountModsAsync(cancellationToken))
            .AsTask()
            .WaitAsync(TimeSpan.FromSeconds(30), cancellationToken);
        Assert.IsType<InvalidOperationException>(laterException);

        Task<Exception?> RunOneCallerAsync() =>
            Task.Run(async () =>
            {
                releaseGate.Wait(cancellationToken);

                return await Record.ExceptionAsync(() => fixture.ModCatalogStore.CountModsAsync(cancellationToken));
            }, cancellationToken);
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
        Assert.Equal(ModCatalogDatabase.SchemaVersion, version);
    }

    [Fact]
    public async Task KeepsItsModsWhenReopenedByANewProviderAfterARestart()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        string databasePath = Path.Combine(directory.Path, "catalog.db");
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        await using (ServiceProvider firstProvider = BuildProvider(databasePath))
        {
            ModCatalogStore store = firstProvider.GetRequiredService<ModCatalogStore>();
            await store.AddModAsync(new Mod { Id = Guid.NewGuid(), Name = "Existing mod" }, cancellationToken);
        }

        SqliteConnection.ClearAllPools();

        await using ServiceProvider secondProvider = BuildProvider(databasePath);
        ModCatalogStore reopenedStore = secondProvider.GetRequiredService<ModCatalogStore>();

        int modCount = await reopenedStore.CountModsAsync(cancellationToken);

        Assert.Equal(1, modCount);

        static ServiceProvider BuildProvider(string databasePath)
        {
            ServiceCollection services = new ServiceCollection();
            services.AddModCatalog(databasePath);

            return services.BuildServiceProvider();
        }
    }

    private static async Task CreateOldSchemaDatabaseAsync(string databasePath, CancellationToken cancellationToken)
    {
        await using SqliteConnection connection = new SqliteConnection($"Data Source={databasePath}");
        await connection.OpenAsync(cancellationToken);
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "CREATE TABLE Mods (Id TEXT); PRAGMA user_version = 1;";
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task<long> ReadUserVersionAsync(string databasePath, CancellationToken cancellationToken)
    {
        await using SqliteConnection connection = new SqliteConnection($"Data Source={databasePath}");
        await connection.OpenAsync(cancellationToken);
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "PRAGMA user_version";

        return Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken));
    }
}
