using System.Net;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.Mods.Directories;
using AzurLaneModManager.Mods.Files;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Api.Tests.Mods;

public sealed class DeleteTests
{
    private readonly ModDirectoryLayout _modDirectoryLayout = new ModDirectoryLayout();

    [Fact]
    public async Task DeletesTheModWithItsDirectory()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("Deleted mod").UploadAndCommitAsync(host);
        string modDirectory = host.GetModDirectory(mod.Id, mod.Name);
        bool directoryExistedBefore = Directory.Exists(modDirectory);

        using HttpResponseMessage deleteResponse = await host.SendAsync(new DeleteModRequest(mod.Id));
        using HttpResponseMessage getResponse = await host.SendAsync(new GetModRequest(mod.Id));
        using HttpResponseMessage secondDeleteResponse = await host.SendAsync(new DeleteModRequest(mod.Id));

        Assert.True(directoryExistedBefore);
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        Assert.False(Directory.Exists(modDirectory));
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, secondDeleteResponse.StatusCode);
    }

    [Fact]
    public async Task KeepsTheModInTheCatalogWhenAFileCannotBeDeleted()
    {
        // Only Windows refuses to delete a file that is open; Linux deletes it anyway.
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Needs Windows: only there does an open file block deleting it.");
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Mod in use", fileCount: 1);
        Mod mod = await testMod.UploadAndCommitAsync(host);
        ModFile file = Assert.Single(mod.Files);
        string filePath = Path.Combine(host.GetModDirectory(mod.Id, mod.Name), _modDirectoryLayout.GetRelativeFilePath(file.TargetPath));

        HttpStatusCode statusWhileOpen;
        await using (FileStream openFile = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            using HttpResponseMessage response = await host.SendAsync(new DeleteModRequest(mod.Id));
            statusWhileOpen = response.StatusCode;
        }

        List<Mod> modsAfterFailedDelete = await host.GetModsAsync();
        using HttpResponseMessage retryResponse = await host.SendAsync(new DeleteModRequest(mod.Id));

        // Files first: a delete that fails leaves the mod in the catalog, never a directory without a catalog entry.
        Assert.Equal(HttpStatusCode.Conflict, statusWhileOpen);
        Assert.Single(modsAfterFailedDelete);
        Assert.Equal(HttpStatusCode.NoContent, retryResponse.StatusCode);
    }
}
