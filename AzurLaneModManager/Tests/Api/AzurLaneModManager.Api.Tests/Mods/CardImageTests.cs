using System.Net;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests;
using AzurLaneModManager.ApiContract.Requests.Drafts;
using AzurLaneModManager.ApiContract.Requests.Edits;
using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.Mods.Directories;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Edits;
using AzurLaneModManager.Mods.Previews;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Api.Tests.Mods;

/// <summary>
/// The card image and the preview's placement: uploaded with a draft or an edit, kept with the preview they belong to, and copied with a duplicate.
/// </summary>
public sealed class CardImageTests
{
    private readonly ModDirectoryLayout _modDirectoryLayout = new ModDirectoryLayout();

    [Fact]
    public async Task ADraftWithACardImageGivesTheModOneWithTheDefaultPlacement()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("With a card", preview: TestMod.PngImage, cardImage: TestMod.JpegImage);

        Mod mod = await testMod.UploadAndCommitAsync(host);

        Assert.True(mod.HasCardImage);
        Assert.Equal(TestMod.JpegImage, await DownloadCardImageAsync(host, mod.Id));
        Assert.True(File.Exists(Path.Combine(host.GetModDirectory(mod.Id, mod.Name), ModDirectoryNames.CardImageFileName + ".jpg")));
        Assert.Equal(TestMod.PngImage, await DownloadAsync(host, new GetModPreviewRequest(mod.Id)));
        AssertPlacement(new ModPreviewPlacement(), Assert.Single(await host.GetModsAsync()).PreviewPlacement);
    }

    [Fact]
    public async Task AModWithoutACardImageHasNone()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("Without a card", preview: TestMod.PngImage).UploadAndCommitAsync(host);

        using HttpResponseMessage response = await host.SendAsync(new GetModCardImageRequest(mod.Id));

        Assert.False(mod.HasCardImage);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ADraftCannotAnnounceACardImageWithoutAPreview()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Card without preview", cardImage: TestMod.JpegImage);

        using HttpResponseMessage response = await host.SendAsync(new StartModDraftRequest(Guid.NewGuid(), testMod.Start));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ADraftIsNotCompleteWithoutItsCardImage()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("Card missing", fileCount: 1, preview: TestMod.PngImage, cardImage: TestMod.JpegImage);
        Guid modId = await testMod.StartDraftAsync(host);
        using HttpResponseMessage fileResponse = await testMod.UploadFileAsync(host, modId, testMod.Files.Keys.Single());
        using HttpResponseMessage previewResponse = await host.SendAsync(new UploadModDraftPreviewRequest(modId, new MemoryStream(TestMod.PngImage)));

        using HttpResponseMessage commitResponse = await host.SendAsync(new CommitModDraftRequest(modId));

        Assert.Equal(HttpStatusCode.Conflict, commitResponse.StatusCode);
    }

    [Fact]
    public async Task ADraftRefusesACardImageItDidNotAnnounce()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        TestMod testMod = TestMod.Factory.Create("No card announced", preview: TestMod.PngImage);
        Guid modId = await testMod.StartDraftAsync(host);

        using HttpResponseMessage response = await host.SendAsync(new UploadModDraftCardImageRequest(modId, new MemoryStream(TestMod.JpegImage)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AnEditSavesANewCardImageAndThePlacement()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("Cropped", preview: TestMod.PngImage, cardImage: TestMod.JpegImage).UploadAndCommitAsync(host);
        ModPreviewPlacement placement = new ModPreviewPlacement { CardCenterX = 0.25, CardCenterY = 0.75, CardZoom = 2, DetailsZoom = 1.5 };
        ModEditStart start = CreateStartKeepingEverything(mod);
        start.CardImageChange = ModPreviewChange.Replace;
        start.PreviewPlacement = placement;

        Mod editedMod = await EditAsync(host, mod.Id, start, TestMod.PngImage);

        Assert.True(editedMod.HasCardImage);
        Assert.Equal(TestMod.PngImage, await DownloadCardImageAsync(host, mod.Id));
        AssertPlacement(placement, editedMod.PreviewPlacement);
        AssertPlacement(placement, Assert.Single(await host.GetModsAsync()).PreviewPlacement);
        Assert.Equal(TestMod.PngImage, await DownloadAsync(host, new GetModPreviewRequest(mod.Id)));
    }

    [Fact]
    public async Task AnEditThatKeepsEverythingKeepsTheCardImageAndThePlacement()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("Kept card", preview: TestMod.PngImage, cardImage: TestMod.JpegImage).UploadAndCommitAsync(host);
        ModPreviewPlacement placement = new ModPreviewPlacement { CardCenterX = 0.1, CardZoom = 3 };
        ModEditStart placementStart = CreateStartKeepingEverything(mod);
        placementStart.PreviewPlacement = placement;
        Mod placedMod = await EditAsync(host, mod.Id, placementStart);
        ModEditStart start = CreateStartKeepingEverything(placedMod);
        start.Description = "Only the description";

        Mod editedMod = await EditAsync(host, mod.Id, start);

        Assert.True(editedMod.HasCardImage);
        Assert.Equal(TestMod.JpegImage, await DownloadCardImageAsync(host, mod.Id));
        AssertPlacement(placement, editedMod.PreviewPlacement);
    }

    [Fact]
    public async Task ReplacingThePreviewRemovesTheCardImageCreatedFromIt()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("New preview, old card", preview: TestMod.PngImage, cardImage: TestMod.JpegImage).UploadAndCommitAsync(host);
        ModEditStart start = CreateStartKeepingEverything(mod);
        start.PreviewChange = ModPreviewChange.Replace;
        await StartEditAsync(host, mod.Id, start);
        using HttpResponseMessage previewResponse = await host.SendAsync(new UploadModEditPreviewRequest(mod.Id, new MemoryStream(TestMod.JpegImage)));

        Mod editedMod = await CommitAsync(host, mod.Id);

        Assert.True(editedMod.HasPreviewImage);
        Assert.False(editedMod.HasCardImage);
        using HttpResponseMessage cardImageResponse = await host.SendAsync(new GetModCardImageRequest(mod.Id));
        Assert.Equal(HttpStatusCode.NotFound, cardImageResponse.StatusCode);
        Assert.Null(_modDirectoryLayout.FindCardImage(host.GetModDirectory(mod.Id, mod.Name)));
    }

    [Fact]
    public async Task RemovingThePreviewRemovesTheCardImage()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("No preview, no card", preview: TestMod.PngImage, cardImage: TestMod.JpegImage).UploadAndCommitAsync(host);
        ModEditStart start = CreateStartKeepingEverything(mod);
        start.PreviewChange = ModPreviewChange.Remove;

        Mod editedMod = await EditAsync(host, mod.Id, start);

        Assert.False(editedMod.HasPreviewImage);
        Assert.False(editedMod.HasCardImage);
        Assert.Null(_modDirectoryLayout.FindCardImage(host.GetModDirectory(mod.Id, mod.Name)));
    }

    [Fact]
    public async Task AnEditCannotGiveACardImageToAModWithoutAPreview()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("Nothing to crop").UploadAndCommitAsync(host);
        ModEditStart start = CreateStartKeepingEverything(mod);
        start.CardImageChange = ModPreviewChange.Replace;

        using HttpResponseMessage response = await host.SendAsync(new StartModEditRequest(mod.Id, start));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData(-0.1, 0.5, 1, 1)]
    [InlineData(0.5, 1.1, 1, 1)]
    [InlineData(0.5, 0.5, ModPreviewPlacement.MinimumZoom - 0.1, 1)]
    [InlineData(0.5, 0.5, 1, ModPreviewPlacement.MaximumZoom + 0.1)]
    public async Task AnEditRefusesAPlacementOutsideItsLimits(double centerX, double centerY, double cardZoom, double detailsZoom)
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("Out of bounds", preview: TestMod.PngImage).UploadAndCommitAsync(host);
        ModEditStart start = CreateStartKeepingEverything(mod);
        start.PreviewPlacement = new ModPreviewPlacement { CardCenterX = centerX, CardCenterY = centerY, CardZoom = cardZoom, DetailsZoom = detailsZoom };

        using HttpResponseMessage response = await host.SendAsync(new StartModEditRequest(mod.Id, start));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AnEditRefusesACardImageItDoesNotReplace()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("Card not replaced", preview: TestMod.PngImage).UploadAndCommitAsync(host);
        await StartEditAsync(host, mod.Id, CreateStartKeepingEverything(mod));

        using HttpResponseMessage response = await host.SendAsync(new UploadModEditCardImageRequest(mod.Id, new MemoryStream(TestMod.JpegImage)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ADuplicateCopiesTheCardImageAndThePlacement()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Mod mod = await TestMod.Factory.Create("Original card", preview: TestMod.PngImage, cardImage: TestMod.JpegImage).UploadAndCommitAsync(host);
        ModPreviewPlacement placement = new ModPreviewPlacement { CardCenterY = 0.2, CardZoom = 1.5, DetailsZoom = 2 };
        ModEditStart start = CreateStartKeepingEverything(mod);
        start.PreviewPlacement = placement;
        await EditAsync(host, mod.Id, start);

        using HttpResponseMessage response = await host.SendAsync(new DuplicateModRequest(mod.Id, new ModDuplicate { Name = "Copied card" }));

        Mod copy = await ApiTestHost.ReadJsonAsync<Mod>(response);
        Assert.True(copy.HasCardImage);
        AssertPlacement(placement, copy.PreviewPlacement);
        Assert.Equal(TestMod.JpegImage, await DownloadCardImageAsync(host, copy.Id));
    }

    private static void AssertPlacement(ModPreviewPlacement expected, ModPreviewPlacement actual)
    {
        Assert.Equal(expected.CardCenterX, actual.CardCenterX);
        Assert.Equal(expected.CardCenterY, actual.CardCenterY);
        Assert.Equal(expected.CardZoom, actual.CardZoom);
        Assert.Equal(expected.DetailsZoom, actual.DetailsZoom);
    }

    // The mod as it is, keeping every file, the preview, the card image and the placement.
    private static ModEditStart CreateStartKeepingEverything(Mod mod) =>
        new ModEditStart
        {
            Name = mod.Name,
            Category = mod.Category,
            KeptFilePaths = mod.Files.Select(file => file.TargetPath).ToList(),
            PreviewPlacement = mod.PreviewPlacement.Copy()
        };

    // Start the edit, send the card image when there is one, and commit; returns the edited mod.
    private static async Task<Mod> EditAsync(ApiTestHost host, Guid modId, ModEditStart start, byte[]? cardImage = null)
    {
        await StartEditAsync(host, modId, start);

        if (cardImage is not null)
        {
            using HttpResponseMessage cardImageResponse = await host.SendAsync(new UploadModEditCardImageRequest(modId, new MemoryStream(cardImage)));
            Assert.Equal(HttpStatusCode.NoContent, cardImageResponse.StatusCode);
        }

        return await CommitAsync(host, modId);
    }

    private static async Task StartEditAsync(ApiTestHost host, Guid modId, ModEditStart start)
    {
        using HttpResponseMessage response = await host.SendAsync(new StartModEditRequest(modId, start));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private static async Task<Mod> CommitAsync(ApiTestHost host, Guid modId)
    {
        using HttpResponseMessage commitResponse = await host.SendAsync(new CommitModEditRequest(modId));
        Assert.Equal(HttpStatusCode.OK, commitResponse.StatusCode);

        return await ApiTestHost.ReadJsonAsync<Mod>(commitResponse);
    }

    private static Task<byte[]> DownloadCardImageAsync(ApiTestHost host, Guid modId) =>
        DownloadAsync(host, new GetModCardImageRequest(modId));

    private static async Task<byte[]> DownloadAsync(ApiTestHost host, ApiRequest request)
    {
        using HttpResponseMessage response = await host.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await response.Content.ReadAsByteArrayAsync();
    }
}
