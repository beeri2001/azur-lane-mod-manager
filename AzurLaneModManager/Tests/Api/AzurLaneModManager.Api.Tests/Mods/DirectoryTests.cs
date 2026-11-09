using System.Net;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Mods;
using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Api.Tests.Mods;

public sealed class DirectoryTests
{
    [Fact]
    public async Task TellsTheModsDirectoryAndTheApisMachine()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("Located", fileCount: 1).UploadAndCommitAsync(host);

        using HttpResponseMessage response = await host.SendAsync(new GetModDirectoryRequest(mod.Id));

        ModDirectoryInfo info = await ApiTestHost.ReadJsonAsync<ModDirectoryInfo>(response);
        Assert.Equal(host.GetModDirectory(mod.Id, mod.Name), info.Path);
        Assert.True(Directory.Exists(info.Path));
        Assert.Equal(Environment.MachineName, info.MachineName);
    }

    [Fact]
    public async Task AnUnknownModIsNotFound()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);

        using HttpResponseMessage response = await host.SendAsync(new GetModDirectoryRequest(Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
