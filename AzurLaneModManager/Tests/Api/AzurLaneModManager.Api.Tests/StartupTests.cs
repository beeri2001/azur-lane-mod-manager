using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Requests.Versions;
using AzurLaneModManager.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.Api.Tests;

public sealed class StartupTests
{
    [Fact]
    public async Task KeepsItsDataInTheTestsDirectoryAndAnswersWithItsIdentity()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);

        StorageLocations storageLocations = host.Services.GetRequiredService<StorageLocations>();
        using HttpResponseMessage response = await host.SendAsync(new GetIdentityRequest());
        string identity = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.StartsWith(directory.Path, Path.GetFullPath(storageLocations.DatabasePath));
        Assert.StartsWith(directory.Path, Path.GetFullPath(storageLocations.ModLibraryDirectory));
        Assert.Equal(AppIdentity.Name, identity);
    }

    // The tests and the Api are one build, so it is the same commit.
    [Fact]
    public async Task AnswersWithTheCommitItWasBuiltFrom()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);

        using HttpResponseMessage response = await host.SendAsync(new GetVersionRequest());
        ApiVersion version = await ApiTestHost.ReadJsonAsync<ApiVersion>(response);

        Assert.NotNull(version.BuildCommit);
        Assert.Equal(new AppBuild().Commit, version.BuildCommit);
    }
}
