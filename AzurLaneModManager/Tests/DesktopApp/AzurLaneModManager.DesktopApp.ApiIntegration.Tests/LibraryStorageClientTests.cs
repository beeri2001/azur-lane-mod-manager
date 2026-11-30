using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.LibraryStorage;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Tests;

public sealed class LibraryStorageClientTests
{
    private const int FileLength = 100;

    [Fact]
    public async Task GetsTheLibrarysSizeAndItsDisksSpace()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        string libraryDirectory = host.Services.GetRequiredService<StorageLocations>().ModLibraryDirectory;
        Directory.CreateDirectory(Path.Combine(libraryDirectory, "mod"));
        File.WriteAllBytes(Path.Combine(libraryDirectory, "mod", "file"), new byte[FileLength]);
        LibraryStorageClient client = new LibraryStorageClient(new ApiRequestSender(new FakeHttpClientFactory(host.Client)));

        LibraryStorageInfo storage = await client.GetLibraryStorageAsync(CreateApi(host), TestContext.Current.CancellationToken);

        Assert.Equal(FileLength, storage.LibraryBytes);
        Assert.Equal(new DriveInfo(libraryDirectory).TotalSize, storage.DiskSpace.TotalBytes);
        Assert.NotNull(storage.DiskSpace.FreeBytes);
    }

    [Fact]
    public async Task GetsTheDiskSpaceAlone()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        string libraryDirectory = host.Services.GetRequiredService<StorageLocations>().ModLibraryDirectory;
        LibraryStorageClient client = new LibraryStorageClient(new ApiRequestSender(new FakeHttpClientFactory(host.Client)));

        DiskSpaceInfo diskSpace = await client.GetDiskSpaceAsync(CreateApi(host), TestContext.Current.CancellationToken);

        Assert.Equal(new DriveInfo(libraryDirectory).TotalSize, diskSpace.TotalBytes);
        Assert.NotNull(diskSpace.FreeBytes);
    }

    private static DiscoveredApi CreateApi(ApiTestHost host) =>
        new DiscoveredApi("Test Api", host.Client.BaseAddress!);
}
