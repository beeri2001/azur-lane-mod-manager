using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.StaleDirectories;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Tests;

public sealed class StaleDirectoryClientTests
{
    private const int FileLength = 100;

    // Older than ModLibraryStorage.StaleAfter, set on the directories instead of waiting.
    private static readonly TimeSpan OldAge = ModLibraryStorage.StaleAfter + TimeSpan.FromMinutes(1);

    [Fact]
    public async Task GetsTheStaleDirectoriesWithTheirFilesAndSize()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        CreateOldOrphanDirectory(host, "orphan");
        StaleDirectoryClient client = new StaleDirectoryClient(new ApiRequestSender(new FakeHttpClientFactory(host.Client)));

        IReadOnlyList<StaleDirectoryInfo> staleDirectories = await client.GetAsync(CreateApi(host), TestContext.Current.CancellationToken);

        StaleDirectoryInfo staleDirectory = Assert.Single(staleDirectories);
        Assert.Equal(("orphan", 2, FileLength * 2L), (staleDirectory.Name, staleDirectory.FileCount, staleDirectory.TotalBytes));
    }

    [Fact]
    public async Task GetsNoStaleDirectoriesFromALibraryWithoutAny()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        StaleDirectoryClient client = new StaleDirectoryClient(new ApiRequestSender(new FakeHttpClientFactory(host.Client)));

        IReadOnlyList<StaleDirectoryInfo> staleDirectories = await client.GetAsync(CreateApi(host), TestContext.Current.CancellationToken);

        Assert.Empty(staleDirectories);
    }

    [Fact]
    public async Task DeletesTheStaleDirectoriesAndSaysWhichWereDeleted()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        string orphanDirectory = CreateOldOrphanDirectory(host, "orphan");
        StaleDirectoryClient client = new StaleDirectoryClient(new ApiRequestSender(new FakeHttpClientFactory(host.Client)));
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        DeleteStaleDirectoriesResult result = await client.DeleteAsync(CreateApi(host), cancellationToken);

        Assert.Equal(["orphan"], result.DeletedNames);
        Assert.Empty(result.Failures);
        Assert.False(Directory.Exists(orphanDirectory));
        Assert.Empty(await client.GetAsync(CreateApi(host), cancellationToken));
    }

    [Fact]
    public async Task SaysWhichStaleDirectoriesCouldNotBeDeleted()
    {
        // Only Windows refuses to delete a file that is open; Linux deletes it anyway.
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Needs Windows: only there does an open file block deleting it.");
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        string lockedDirectory = CreateOldOrphanDirectory(host, "locked orphan");
        CreateOldOrphanDirectory(host, "free orphan");
        StaleDirectoryClient client = new StaleDirectoryClient(new ApiRequestSender(new FakeHttpClientFactory(host.Client)));

        DeleteStaleDirectoriesResult result;
        await using (FileStream openFile = new FileStream(Directory.GetFiles(lockedDirectory)[0], FileMode.Open, FileAccess.Read, FileShare.None))
            result = await client.DeleteAsync(CreateApi(host), TestContext.Current.CancellationToken);

        Assert.Equal(["free orphan"], result.DeletedNames);
        Assert.Equal("locked orphan", Assert.Single(result.Failures).Name);
    }

    private static DiscoveredApi CreateApi(ApiTestHost host) =>
        new DiscoveredApi("Test Api", host.Client.BaseAddress!);

    // A directory in the library that no mod and no draft points to, and that nothing has written to for a while.
    private static string CreateOldOrphanDirectory(ApiTestHost host, string name)
    {
        StorageLocations storageLocations = host.Services.GetRequiredService<StorageLocations>();
        string orphanDirectory = Path.Combine(storageLocations.ModLibraryDirectory, name);
        string paintingDirectory = Path.Combine(orphanDirectory, "painting");
        Directory.CreateDirectory(paintingDirectory);
        File.WriteAllBytes(Path.Combine(paintingDirectory, "first"), new byte[FileLength]);
        File.WriteAllBytes(Path.Combine(orphanDirectory, "second"), new byte[FileLength]);

        DateTime oldTime = DateTime.UtcNow - OldAge;
        foreach (string file in Directory.EnumerateFiles(orphanDirectory, "*", SearchOption.AllDirectories))
            File.SetLastWriteTimeUtc(file, oldTime);

        Directory.SetLastWriteTimeUtc(paintingDirectory, oldTime);
        Directory.SetLastWriteTimeUtc(orphanDirectory, oldTime);

        return orphanDirectory;
    }
}
