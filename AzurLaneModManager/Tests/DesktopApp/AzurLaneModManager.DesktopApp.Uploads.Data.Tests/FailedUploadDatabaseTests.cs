using AzurLaneModManager.Databases;
using AzurLaneModManager.DesktopApp.Tests.Support;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Tests.Support.Catalogs;
using Microsoft.Data.Sqlite;

namespace AzurLaneModManager.DesktopApp.Uploads.Data.Tests;

public sealed class FailedUploadDatabaseTests
{
    // The tables and columns a migration may drop, as DatabaseMigrations.GetDroppedTablesAndColumns describes them; one goes in only once it is checked that
    //  nothing still needed is lost with it.
    // Mods no longer have tags (user, 2026-11-14).
    private static readonly HashSet<string> ApprovedDrops = new HashSet<string>
    {
        "20261114175724_RemoveModTags: column ProposedMods.ModDraft_Tags"
    };

    [Fact]
    public void TheModelHasNoChangesWithoutAMigration() =>
        Assert.False(DatabaseMigrations.HasModelChangesWithoutAMigration<FailedUploadDbContext>(), "The failed uploads' model changed: add a migration (see DatabaseSchemas.FailedUploads).");

    [Fact]
    public void NoMigrationDropsATableOrAColumnThatIsNotApproved() =>
        Assert.Subset(ApprovedDrops, DatabaseMigrations.GetDroppedTablesAndColumns<FailedUploadDbContext>().ToHashSet());

    // The rows are written straight into the tables of the first migration, which is all a file of the last version before the migrations has.
    [Fact]
    public async Task AdoptsFailedUploadsCreatedBeforeMigrations()
    {
        await using FailedUploadFixture fixture = new FailedUploadFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await DatabaseMigrations.CreateBeforeMigrationsAsync<FailedUploadDbContext>(fixture.DatabasePath, DatabaseSchemas.FailedUploads, cancellationToken);
        Guid proposedModId = Guid.NewGuid();
        await ExecuteAsync(fixture.DatabasePath, $"INSERT INTO ProposedMods VALUES ('{proposedModId}', '[]', '[]', 0, 0, 0.5, 0.5, 1, 1, 'Existing mod', '', '[]', NULL, 'Skin', NULL, '[]', '[]', NULL, 0, 'mods/Existing mod', 10, '[]', '[]', '[]', '[]', '[]');", cancellationToken);
        await ExecuteAsync(fixture.DatabasePath, $"INSERT INTO FailedUploads VALUES ('{proposedModId}', 1, 0, NULL, NULL, '2026-11-06 12:00:00');", cancellationToken);

        IReadOnlyList<FailedUpload> failedUploads = await fixture.CreateStore().GetFailedUploadsAsync(cancellationToken);

        Assert.Equal(proposedModId, Assert.Single(failedUploads).ProposedMod.Id);
        Assert.Empty(await DatabaseMigrations.GetPendingMigrationsAsync<FailedUploadDbContext>(fixture.DatabasePath, cancellationToken));
    }

    // The category of a painting of a character that is not a ship was called "story-painting" before.
    [Fact]
    public async Task TurnsStoryPaintingsIntoCharacterPaintings()
    {
        await using FailedUploadFixture fixture = new FailedUploadFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await DatabaseMigrations.CreateBeforeMigrationsAsync<FailedUploadDbContext>(fixture.DatabasePath, DatabaseSchemas.FailedUploads, cancellationToken);
        Guid proposedModId = Guid.NewGuid();
        await ExecuteAsync(fixture.DatabasePath, $"INSERT INTO ProposedMods VALUES ('{proposedModId}', '[]', '[]', 0, 0, 0.5, 0.5, 1, 1, 'Painting', '', '[]', NULL, 'story-painting', 'static', '[]', '[]', NULL, 0, 'mods/Painting', 10, '[]', '[]', '[]', '[]', '[]');", cancellationToken);
        await ExecuteAsync(fixture.DatabasePath, $"INSERT INTO FailedUploads VALUES ('{proposedModId}', 1, 0, NULL, NULL, '2026-11-06 12:00:00');", cancellationToken);

        IReadOnlyList<FailedUpload> failedUploads = await fixture.CreateStore().GetFailedUploadsAsync(cancellationToken);

        Assert.Equal(ModConstants.Categories.CharacterPainting, Assert.Single(failedUploads).ProposedMod.ModDraft.Category);
    }

    // The ids were called the ship ids before, when a mod could only be for ships.
    [Fact]
    public async Task KeepsTheShipsOfDraftsAsTheirShipsOrCharacters()
    {
        await using FailedUploadFixture fixture = new FailedUploadFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await DatabaseMigrations.CreateBeforeMigrationsAsync<FailedUploadDbContext>(fixture.DatabasePath, DatabaseSchemas.FailedUploads, cancellationToken);
        Guid proposedModId = Guid.NewGuid();
        await ExecuteAsync(fixture.DatabasePath, $"INSERT INTO ProposedMods VALUES ('{proposedModId}', '[]', '[]', 0, 0, 0.5, 0.5, 1, 1, 'Takao', '', '[]', NULL, 'skin', 'static', '[30311]', '[]', NULL, 0, 'mods/Takao', 10, '[]', '[]', '[]', '[]', '[]');", cancellationToken);
        await ExecuteAsync(fixture.DatabasePath, $"INSERT INTO FailedUploads VALUES ('{proposedModId}', 1, 0, NULL, NULL, '2026-11-06 12:00:00');", cancellationToken);

        IReadOnlyList<FailedUpload> failedUploads = await fixture.CreateStore().GetFailedUploadsAsync(cancellationToken);

        Assert.Equal([30311], Assert.Single(failedUploads).ProposedMod.ModDraft.ShipOrCharacterIds);
    }

    // Only the last version before the migrations can be adopted; an older file is left as it is.
    [Fact]
    public async Task RefusesAnOlderFileWithoutMigrations()
    {
        await using FailedUploadFixture fixture = new FailedUploadFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await ExecuteAsync(fixture.DatabasePath, $"CREATE TABLE FailedUploads (Id TEXT); INSERT INTO FailedUploads VALUES ('old'); PRAGMA application_id = {DatabaseSchemas.FailedUploads.ApplicationId}; PRAGMA user_version = 0;", cancellationToken);

        Exception? exception = await Record.ExceptionAsync(() => fixture.CreateStore().GetFailedUploadsAsync(cancellationToken));

        Assert.Equal(DatabaseRefusal.OlderThanMigrations, Assert.IsType<DatabaseRefusedException>(exception).Refusal);
        Assert.Equal(1, await ReadNumberAsync(fixture.DatabasePath, "SELECT COUNT(*) FROM FailedUploads", cancellationToken));
    }

    // A setting that points the desktop app at the mod catalog must never cost the catalog.
    [Fact]
    public async Task NeverTouchesTheModCatalog()
    {
        await using FailedUploadFixture fixture = new FailedUploadFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await ExecuteAsync(fixture.DatabasePath, $"CREATE TABLE Mods (Id TEXT); INSERT INTO Mods VALUES ('kept'); PRAGMA application_id = {DatabaseSchemas.ModCatalog.ApplicationId}; PRAGMA user_version = {DatabaseSchemas.ModCatalog.Version};", cancellationToken);

        Exception? exception = await Record.ExceptionAsync(() => fixture.CreateStore().GetFailedUploadsAsync(cancellationToken));

        Assert.Equal(DatabaseRefusal.OtherKindOfDatabase, Assert.IsType<DatabaseRefusedException>(exception).Refusal);
        Assert.Equal(1, await ReadNumberAsync(fixture.DatabasePath, "SELECT COUNT(*) FROM Mods", cancellationToken));
    }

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
