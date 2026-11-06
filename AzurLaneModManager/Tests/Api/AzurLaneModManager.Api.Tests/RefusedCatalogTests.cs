using System.Net;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests;
using AzurLaneModManager.ApiContract.Requests.Drafts;
using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.ApiContract.Requests.Versions;
using AzurLaneModManager.Databases;
using AzurLaneModManager.Tests.Support;
using Microsoft.Data.Sqlite;

namespace AzurLaneModManager.Api.Tests;

// A catalog the Api refuses (another kind of database here; one a newer build migrated, or one older than the migrations, is refused the same way) leaves the Api
//  running: the routes that need the catalog say it is unavailable, and the apps can still find the Api and compare versions.
public sealed class RefusedCatalogTests
{
    [Fact]
    public async Task AnswersTheCatalogsRoutesAsUnavailableAndStillAnswersWithItsIdentityAndVersion()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await CreateOtherKindOfDatabaseAsync(Path.Combine(directory.Path, "catalog.db"));
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);

        HttpStatusCode modsStatus = await GetStatusAsync(new GetModsRequest());
        HttpStatusCode draftsStatus = await GetStatusAsync(new GetModDraftsRequest());
        HttpStatusCode identityStatus = await GetStatusAsync(new GetIdentityRequest());
        HttpStatusCode versionStatus = await GetStatusAsync(new GetVersionRequest());

        Assert.Equal(HttpStatusCode.ServiceUnavailable, modsStatus);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, draftsStatus);
        Assert.Equal(HttpStatusCode.OK, identityStatus);
        Assert.Equal(HttpStatusCode.OK, versionStatus);

        async Task<HttpStatusCode> GetStatusAsync(ApiRequest request)
        {
            using HttpResponseMessage response = await host.SendAsync(request);

            return response.StatusCode;
        }
    }

    // Not pooled, so nothing keeps the file open once the connection is disposed.
    private static async Task CreateOtherKindOfDatabaseAsync(string databasePath)
    {
        await using SqliteConnection connection = new SqliteConnection($"Data Source={databasePath};Pooling=False");
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using SqliteCommand command = connection.CreateCommand();
        command.CommandText = $"CREATE TABLE Other (Id TEXT); PRAGMA application_id = {DatabaseSchemas.FailedUploads.ApplicationId};";
        await command.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }
}
