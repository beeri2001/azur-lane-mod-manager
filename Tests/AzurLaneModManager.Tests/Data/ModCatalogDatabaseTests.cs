using AzurLaneModManager.Core.Mods;
using AzurLaneModManager.Data;
using AzurLaneModManager.Tests.Support;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.Tests.Data;

public sealed class ModCatalogDatabaseTests
{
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
            Assert.Equal(ModCatalogDatabase.SchemaVersion, version);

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
        Assert.Equal(ModCatalogDatabase.SchemaVersion, version);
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

        static ServiceProvider BuildProvider(string databasePath)
        {
            ServiceCollection services = new ServiceCollection();
            services.AddModCatalog(databasePath);

            return services.BuildServiceProvider();
        }
    }

    private static Mod BuildMod(string name) =>
        new Mod { Id = Guid.NewGuid(), Name = name };

    // These connections are not pooled, so nothing of them keeps the file open once they are disposed.
    private static async Task CreateOldSchemaDatabaseAsync(string databasePath, CancellationToken cancellationToken)
    {
        await using SqliteConnection connection = new SqliteConnection($"Data Source={databasePath};Pooling=False");
        await connection.OpenAsync(cancellationToken);
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "CREATE TABLE Mods (Id TEXT); PRAGMA user_version = 1;";
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task<long> ReadUserVersionAsync(string databasePath, CancellationToken cancellationToken)
    {
        await using SqliteConnection connection = new SqliteConnection($"Data Source={databasePath};Pooling=False");
        await connection.OpenAsync(cancellationToken);
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = "PRAGMA user_version";

        return Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken));
    }
}
