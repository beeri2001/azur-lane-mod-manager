using System.Net;
using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.LibraryStorage;
using AzurLaneModManager.ApiContract.Requests.LibraryStorage;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.Api.Tests.LibraryStorage;

public sealed class LibraryStorageTests
{
    private const int FileLength = 100;

    [Fact]
    public async Task ReportsTheSizeOfEveryFileInTheLibrary()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        string libraryDirectory = GetLibraryDirectory(host);
        Directory.CreateDirectory(Path.Combine(libraryDirectory, "first", "painting"));
        File.WriteAllBytes(Path.Combine(libraryDirectory, "first", "painting", "one"), new byte[FileLength]);
        File.WriteAllBytes(Path.Combine(libraryDirectory, "first", "two"), new byte[FileLength]);
        Directory.CreateDirectory(Path.Combine(libraryDirectory, "second"));
        File.WriteAllBytes(Path.Combine(libraryDirectory, "second", "three"), new byte[FileLength]);

        LibraryStorageInfo storage = await GetLibraryStorageAsync(host);

        Assert.Equal(FileLength * 3L, storage.LibraryBytes);
    }

    [Fact]
    public async Task CountsTheFilesOfAnUploadedMod()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("Uploaded mod").UploadAndCommitAsync(host);
        long modBytes = new DirectoryInfo(host.GetModDirectory(mod.Id, mod.Name)).GetFiles("*", SearchOption.AllDirectories).Sum(file => file.Length);

        LibraryStorageInfo storage = await GetLibraryStorageAsync(host);

        Assert.True(modBytes > 0);
        Assert.Equal(modBytes, storage.LibraryBytes);
    }

    [Fact]
    public async Task ReportsTheDiskSpaceOfTheLibrarysDisk()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        long diskBytes = new DriveInfo(GetLibraryDirectory(host)).TotalSize;

        using HttpResponseMessage response = await host.SendAsync(new GetDiskSpaceRequest());
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        DiskSpaceInfo diskSpace = await ApiTestHost.ReadJsonAsync<DiskSpaceInfo>(response);

        AssertDiskSpace(diskBytes, diskSpace);
    }

    [Fact]
    public async Task ReportsTheDiskSpaceWithTheLibrarysSize()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        long diskBytes = new DriveInfo(GetLibraryDirectory(host)).TotalSize;

        LibraryStorageInfo storage = await GetLibraryStorageAsync(host);

        AssertDiskSpace(diskBytes, storage.DiskSpace);
    }

    // The free space changes while the tests run, so only its range is checked.
    private static void AssertDiskSpace(long diskBytes, DiskSpaceInfo diskSpace)
    {
        Assert.Equal(diskBytes, diskSpace.TotalBytes);
        Assert.NotNull(diskSpace.FreeBytes);
        Assert.InRange(diskSpace.FreeBytes.Value, 1, diskBytes);
    }

    private static async Task<LibraryStorageInfo> GetLibraryStorageAsync(ApiTestHost host)
    {
        using HttpResponseMessage response = await host.SendAsync(new GetLibraryStorageRequest());
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await ApiTestHost.ReadJsonAsync<LibraryStorageInfo>(response);
    }

    private static string GetLibraryDirectory(ApiTestHost host) =>
        host.Services.GetRequiredService<StorageLocations>().ModLibraryDirectory;
}
