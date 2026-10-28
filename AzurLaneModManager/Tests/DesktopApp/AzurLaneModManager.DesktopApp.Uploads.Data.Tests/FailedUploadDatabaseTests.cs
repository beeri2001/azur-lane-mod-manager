using AzurLaneModManager.Databases;
using AzurLaneModManager.DesktopApp.Tests.Support;
using AzurLaneModManager.Tests.Support;
using Microsoft.Data.Sqlite;

namespace AzurLaneModManager.DesktopApp.Uploads.Data.Tests;

public sealed class FailedUploadDatabaseTests
{
    // The tables as DatabaseSchemas.FailedUploads' version has them; see TheTablesHaveNotChangedWithoutANewVersion.
    private const int RecordedVersion = 10;
    private const string RecordedTablesFingerprint = "F0F488410A2EAEAB";

    [Fact]
    public void TheTablesHaveNotChangedWithoutANewVersion()
    {
        string fingerprint = DatabaseTables.Fingerprint<FailedUploadDbContext>(options => new FailedUploadDbContext(options));

        Assert.True(fingerprint == RecordedTablesFingerprint, $"The failed uploads' tables changed (now {fingerprint}): raise DatabaseSchemas.FailedUploads' version, and record both here.");
        Assert.Equal(RecordedVersion, DatabaseSchemas.FailedUploads.Version);
    }

    [Fact]
    public async Task RecreatesAnOutdatedDatabaseEmpty()
    {
        await using FailedUploadFixture fixture = new FailedUploadFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await ExecuteAsync(fixture.DatabasePath, $"CREATE TABLE FailedUploads (Id TEXT); INSERT INTO FailedUploads VALUES ('old'); PRAGMA application_id = {DatabaseSchemas.FailedUploads.ApplicationId}; PRAGMA user_version = 0;", cancellationToken);

        IReadOnlyList<FailedUpload> failedUploads = await fixture.CreateStore().GetFailedUploadsAsync(cancellationToken);

        Assert.Empty(failedUploads);
        Assert.Equal(DatabaseSchemas.FailedUploads.Version, await ReadNumberAsync(fixture.DatabasePath, "PRAGMA user_version", cancellationToken));
    }

    // A setting that points the desktop app at the mod catalog must never cost the catalog.
    [Fact]
    public async Task NeverTouchesTheModCatalog()
    {
        await using FailedUploadFixture fixture = new FailedUploadFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await ExecuteAsync(fixture.DatabasePath, $"CREATE TABLE Mods (Id TEXT); INSERT INTO Mods VALUES ('kept'); PRAGMA application_id = {DatabaseSchemas.ModCatalog.ApplicationId}; PRAGMA user_version = {DatabaseSchemas.ModCatalog.Version};", cancellationToken);

        Exception? exception = await Record.ExceptionAsync(() => fixture.CreateStore().GetFailedUploadsAsync(cancellationToken));

        Assert.IsType<InvalidOperationException>(exception);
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
