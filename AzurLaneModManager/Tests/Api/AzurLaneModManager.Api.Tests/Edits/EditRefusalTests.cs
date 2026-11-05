using System.Net;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests.Edits;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Edits;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Api.Tests.Edits;

public sealed class EditRefusalTests
{
    [Fact]
    public async Task RefusesAnUnknownMod()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("Known mod").UploadAndCommitAsync(host);

        using HttpResponseMessage response = await host.SendAsync(new StartModEditRequest(Guid.NewGuid(), CreateStartKeepingEverything(mod)));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task RefusesASecondEditOfTheSameMod()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("Edited once").UploadAndCommitAsync(host);
        using HttpResponseMessage firstResponse = await host.SendAsync(new StartModEditRequest(mod.Id, CreateStartKeepingEverything(mod)));

        using HttpResponseMessage secondResponse = await host.SendAsync(new StartModEditRequest(mod.Id, CreateStartKeepingEverything(mod)));

        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
    }

    [Fact]
    public async Task RefusesTheNameOfAnotherMod()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        await TestMod.Factory.Create("Taken name").UploadAndCommitAsync(host);
        Mod mod = await TestMod.Factory.Create("Own name").UploadAndCommitAsync(host);
        ModEditStart start = CreateStartKeepingEverything(mod);
        start.Name = "Taken name";

        using HttpResponseMessage response = await host.SendAsync(new StartModEditRequest(mod.Id, start));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task RefusesTheNameOfADraft()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        await TestMod.Factory.Create("Drafted name").StartDraftAsync(host);
        Mod mod = await TestMod.Factory.Create("Own name").UploadAndCommitAsync(host);
        ModEditStart start = CreateStartKeepingEverything(mod);
        start.Name = "Drafted name";

        using HttpResponseMessage response = await host.SendAsync(new StartModEditRequest(mod.Id, start));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task RefusesAnEmptyNameOrCategory()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("Needs a name").UploadAndCommitAsync(host);
        ModEditStart withoutName = CreateStartKeepingEverything(mod);
        withoutName.Name = "  ";
        ModEditStart withoutCategory = CreateStartKeepingEverything(mod);
        withoutCategory.Category = "";

        using HttpResponseMessage nameResponse = await host.SendAsync(new StartModEditRequest(mod.Id, withoutName));
        using HttpResponseMessage categoryResponse = await host.SendAsync(new StartModEditRequest(mod.Id, withoutCategory));

        Assert.Equal(HttpStatusCode.BadRequest, nameResponse.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, categoryResponse.StatusCode);
    }

    [Fact]
    public async Task RefusesAModWithoutFiles()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("Needs files").UploadAndCommitAsync(host);
        ModEditStart start = CreateStartKeepingEverything(mod);
        start.KeptFilePaths = [];

        using HttpResponseMessage response = await host.SendAsync(new StartModEditRequest(mod.Id, start));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RefusesKeepingAFileTheModDoesNotHave()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("Keeps too much").UploadAndCommitAsync(host);
        ModEditStart start = CreateStartKeepingEverything(mod);
        start.KeptFilePaths.Add("AssetBundles/painting/not_in_the_mod");

        using HttpResponseMessage response = await host.SendAsync(new StartModEditRequest(mod.Id, start));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("AssetBundles/../outside")]
    [InlineData("AssetBundles/.edit/file")]
    public async Task RefusesUploadingToAPathOutsideTheModsFiles(string path)
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("Bad path").UploadAndCommitAsync(host);
        ModEditStart start = CreateStartKeepingEverything(mod);
        start.UploadedFilePaths = [path];

        using HttpResponseMessage response = await host.SendAsync(new StartModEditRequest(mod.Id, start));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RefusesAFileThatIsBothKeptAndUploaded()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("Kept and uploaded").UploadAndCommitAsync(host);
        ModEditStart start = CreateStartKeepingEverything(mod);
        start.UploadedFilePaths = [start.KeptFilePaths[0]];

        using HttpResponseMessage response = await host.SendAsync(new StartModEditRequest(mod.Id, start));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RefusesAFileOrPreviewTheEditDidNotAnnounce()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("Announced nothing").UploadAndCommitAsync(host);
        using HttpResponseMessage startResponse = await host.SendAsync(new StartModEditRequest(mod.Id, CreateStartKeepingEverything(mod)));

        using HttpResponseMessage fileResponse = await host.SendAsync(
            new UploadModEditFileRequest(mod.Id, mod.Files[0].TargetPath, new MemoryStream([1, 2, 3])));
        using HttpResponseMessage previewResponse = await host.SendAsync(
            new UploadModEditPreviewRequest(mod.Id, new MemoryStream(TestMod.PngImage)));

        Assert.Equal(HttpStatusCode.BadRequest, fileResponse.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, previewResponse.StatusCode);
    }

    [Fact]
    public async Task RefusesFilesForAModThatIsNotBeingEdited()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("Not being edited").UploadAndCommitAsync(host);

        using HttpResponseMessage fileResponse = await host.SendAsync(
            new UploadModEditFileRequest(mod.Id, mod.Files[0].TargetPath, new MemoryStream([1, 2, 3])));
        using HttpResponseMessage commitResponse = await host.SendAsync(new CommitModEditRequest(mod.Id));

        Assert.Equal(HttpStatusCode.NotFound, fileResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, commitResponse.StatusCode);
    }

    [Fact]
    public async Task RefusesToCommitBeforeEverythingArrived()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("Incomplete edit").UploadAndCommitAsync(host);
        ModEditStart start = CreateStartKeepingEverything(mod);
        start.UploadedFilePaths = ["AssetBundles/painting/still_missing"];
        start.PreviewChange = ModPreviewChange.Replace;
        using HttpResponseMessage startResponse = await host.SendAsync(new StartModEditRequest(mod.Id, start));

        using HttpResponseMessage commitResponse = await host.SendAsync(new CommitModEditRequest(mod.Id));

        Assert.Equal(HttpStatusCode.Conflict, commitResponse.StatusCode);
        string problem = await commitResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.Contains("still_missing", problem);
        Assert.Contains("preview", problem);
        Assert.Equal(mod.Revision, Assert.Single(await host.GetModsAsync()).Revision);
    }

    private static ModEditStart CreateStartKeepingEverything(Mod mod) =>
        new ModEditStart
        {
            Name = mod.Name,
            Category = mod.Category,
            KeptFilePaths = mod.Files.Select(file => file.TargetPath).ToList()
        };
}
