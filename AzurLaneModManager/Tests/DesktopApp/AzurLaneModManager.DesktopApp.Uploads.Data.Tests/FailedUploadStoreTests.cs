using AzurLaneModManager.DesktopApp.Tests.Support;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Drafts;

namespace AzurLaneModManager.DesktopApp.Uploads.Data.Tests;

public sealed class FailedUploadStoreTests
{
    private static readonly Uri ModServer = new Uri("http://127.0.0.1:5050/");

    [Fact]
    public async Task KeepsAFailedUploadWithItsProposalAndFilesInTheirOrderAfterARestart()
    {
        await using FailedUploadFixture fixture = new FailedUploadFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        Guid leftDraftId = Guid.NewGuid();
        FailedUpload failedUpload = new FailedUpload(CreateProposedMod("Takao - Bunny", ["gaoxiong_4_tex", "gaoxiong_4"]), false, ModUploadOutcome.NameTaken, leftDraftId, ModServer, DateTime.UtcNow);

        await fixture.CreateStore().SaveAsync([failedUpload], [], cancellationToken);
        FailedUpload kept = Assert.Single(await fixture.CreateStore().GetFailedUploadsAsync(cancellationToken));

        Assert.Equal(failedUpload.ProposedMod.Id, kept.ProposedMod.Id);
        Assert.Equal(ModUploadOutcome.NameTaken, kept.Outcome);
        Assert.Equal(leftDraftId, kept.LeftDraftId);
        Assert.Equal(ModServer, kept.LeftDraftServer);
        Assert.Equal("Takao - Bunny", kept.ProposedMod.ModDraft.Name);
        Assert.Equal(["dynamic"], kept.ProposedMod.ModDraft.Tags);
        Assert.Equal([ManualReviewReason.NameNotUnique], kept.ProposedMod.ManualReviewReasons);
        Assert.Equal(["gaoxiong_4_tex", "gaoxiong_4"], kept.ProposedMod.Files.Select(file => file.FileName));
        Assert.Equal("AssetBundles/painting/gaoxiong_4_tex", kept.ProposedMod.Files[0].TargetPath);
    }

    [Fact]
    public async Task PreparesANewDatabaseAndKeepsWhatAnExistingOneHolds()
    {
        await using FailedUploadFixture fixture = new FailedUploadFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        await fixture.CreateStore().PrepareAsync(cancellationToken);
        Assert.True(File.Exists(fixture.DatabasePath));

        FailedUpload failedUpload = CreateFailedUpload("Atago - Bunny", ["aidang_2"]);
        await fixture.CreateStore().SaveAsync([failedUpload], [], cancellationToken);
        FailedUploadStore restarted = fixture.CreateStore();
        await restarted.PrepareAsync(cancellationToken);

        Assert.Equal(failedUpload.ProposedMod.Id, Assert.Single(await restarted.GetFailedUploadsAsync(cancellationToken)).ProposedMod.Id);
    }

    [Fact]
    public async Task UpdatesTheFailedUploadOfAProposalThatFailsAgainInItsPlace()
    {
        await using FailedUploadFixture fixture = new FailedUploadFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        FailedUpload failedUpload = CreateFailedUpload("Takao - Bunny", ["gaoxiong_4"]);
        await fixture.CreateStore().SaveAsync([failedUpload], [], cancellationToken);
        FailedUpload stored = Assert.Single(await fixture.CreateStore().GetFailedUploadsAsync(cancellationToken));
        stored.ProposedMod.ModDraft.Name = "Takao - Renamed";
        FailedUpload failedAgain = new FailedUpload(stored.ProposedMod, isChecked: true, ModUploadOutcome.FileUnreadable, null, null, DateTime.UtcNow);

        await fixture.CreateStore().SaveAsync([failedAgain], [], cancellationToken);
        FailedUpload kept = Assert.Single(await fixture.CreateStore().GetFailedUploadsAsync(cancellationToken));

        Assert.Equal(failedUpload.ProposedMod.Id, kept.ProposedMod.Id);
        Assert.Equal(ModUploadOutcome.FileUnreadable, kept.Outcome);
        Assert.True(kept.IsChecked);
        Assert.Equal("Takao - Renamed", kept.ProposedMod.ModDraft.Name);
        Assert.Single(kept.ProposedMod.Files);
    }

    [Fact]
    public async Task RemovesOneFailedUploadWithItsProposalAndKeepsTheOthers()
    {
        await using FailedUploadFixture fixture = new FailedUploadFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        FailedUpload atago = CreateFailedUpload("Atago - Bunny", ["aidang_4"]);
        FailedUpload takao = CreateFailedUpload("Takao - Bunny", ["gaoxiong_4"]);
        await fixture.CreateStore().SaveAsync([atago, takao], [], cancellationToken);

        await fixture.CreateStore().RemoveAsync(atago.ProposedMod.Id, cancellationToken);
        FailedUpload kept = Assert.Single(await fixture.CreateStore().GetFailedUploadsAsync(cancellationToken));

        Assert.Equal(takao.ProposedMod.Id, kept.ProposedMod.Id);
        Assert.Equal(["gaoxiong_4"], kept.ProposedMod.Files.Select(file => file.FileName));
    }

    [Fact]
    public async Task KeepsWhatChangedSinceTheExportOfAModInTheSuitesOwnFormat()
    {
        await using FailedUploadFixture fixture = new FailedUploadFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        ProposedFile changedFile = new ProposedFile(Path.Combine("C:", "Mods", "Takao", "painting", "gaoxiong_4"), "gaoxiong_4", "painting", isChangedSinceExport: true);
        ModDraftStart draft = new ModDraftStart { Name = "Takao - Bunny", Category = "skin" };
        ProposedMod proposedMod = new ProposedMod(draft, [changedFile], null, Path.Combine("C:", "Mods", "Takao"), ModLayout.MetadataFile, [ManualReviewReason.ListedFileMissing, ManualReviewReason.ListedFileChanged], ["AssetBundles/painting/gaoxiong_4_tex"]);

        await fixture.CreateStore().SaveAsync([new FailedUpload(proposedMod, true, ModUploadOutcome.Failed, null, null, DateTime.UtcNow)], [], cancellationToken);
        ProposedMod kept = Assert.Single(await fixture.CreateStore().GetFailedUploadsAsync(cancellationToken)).ProposedMod;

        Assert.Equal(ModLayout.MetadataFile, kept.Layout);
        Assert.True(Assert.Single(kept.Files).IsChangedSinceExport);
        Assert.Equal(["AssetBundles/painting/gaoxiong_4_tex"], kept.MissingFilePaths);
    }

    [Fact]
    public async Task KeepsTheFilesNamedOtherwiseThanTheirBundlesAndTheFilesLeftOut()
    {
        await using FailedUploadFixture fixture = new FailedUploadFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        string renamedPath = Path.Combine("C:", "Mods", "Takao", "painting", "renamed");
        string leftOutPath = Path.Combine("C:", "Mods", "Takao", "painting", "notes_tex");
        ProposedFile renamedFile = new ProposedFile(renamedPath, "gaoxiong_4", "painting", isNamedOtherwise: true);
        ModDraftStart draft = new ModDraftStart { Name = "Takao - Bunny", Category = "skin" };
        ProposedMod proposedMod = new ProposedMod(draft, [renamedFile], null, Path.Combine("C:", "Mods", "Takao"), ModLayout.ModDirectory, [ManualReviewReason.FilesLeftOut], leftOutFilePaths: [leftOutPath]);

        await fixture.CreateStore().SaveAsync([new FailedUpload(proposedMod, true, ModUploadOutcome.Failed, null, null, DateTime.UtcNow)], [], cancellationToken);
        ProposedMod kept = Assert.Single(await fixture.CreateStore().GetFailedUploadsAsync(cancellationToken)).ProposedMod;

        Assert.True(Assert.Single(kept.Files).IsNamedOtherwise);
        Assert.Equal([leftOutPath], kept.LeftOutFilePaths);
        Assert.Equal([ManualReviewReason.FilesLeftOut], kept.ManualReviewReasons);
    }

    // The draft announces none of them: the user unticked keeping them, which the next review shows again.
    [Fact]
    public async Task KeepsTheUnusedFilesAndWhetherTheDraftAnnouncesThem()
    {
        await using FailedUploadFixture fixture = new FailedUploadFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        ModDraftStart draft = new ModDraftStart { Name = "Takao - Bunny", Category = "skin", UnusedFilePaths = [] };
        ProposedFile file = new ProposedFile(Path.Combine("C:", "Mods", "Takao", "painting", "gaoxiong_4"), "gaoxiong_4", "painting");
        ProposedMod proposedMod = new ProposedMod(draft, [file], null, Path.Combine("C:", "Mods", "Takao"), ModLayout.ModDirectory, [], unusedFilePaths: ["readme.txt", "screens/1.png"]);

        await fixture.CreateStore().SaveAsync([new FailedUpload(proposedMod, false, ModUploadOutcome.Failed, null, null, DateTime.UtcNow)], [], cancellationToken);
        ProposedMod kept = Assert.Single(await fixture.CreateStore().GetFailedUploadsAsync(cancellationToken)).ProposedMod;

        Assert.Equal(["readme.txt", "screens/1.png"], kept.UnusedFilePaths);
        Assert.Empty(kept.ModDraft.UnusedFilePaths);
    }

    // A preview created from the mod's bundles is kept as the mod's preview, so its next upload sends it too.
    [Fact]
    public async Task KeepsAPreviewCreatedFromTheBundles()
    {
        await using FailedUploadFixture fixture = new FailedUploadFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        string previewPath = Path.Combine("C:", "Data", "created-previews", "takao.png");
        ProposedMod proposedMod = CreateProposedMod("Takao - Bunny", ["gaoxiong_4"]);
        proposedMod.UseCreatedPreview(previewPath);

        await fixture.CreateStore().SaveAsync([new FailedUpload(proposedMod, false, ModUploadOutcome.Failed, null, null, DateTime.UtcNow)], [], cancellationToken);
        ProposedMod kept = Assert.Single(await fixture.CreateStore().GetFailedUploadsAsync(cancellationToken)).ProposedMod;

        Assert.Equal(previewPath, kept.PreviewImagePath);
        Assert.True(kept.IsPreviewCreated);
        Assert.True(kept.ModDraft.HasPreviewImage);
    }

    private static FailedUpload CreateFailedUpload(string name, IReadOnlyList<string> fileNames) =>
        new FailedUpload(CreateProposedMod(name, fileNames), false, ModUploadOutcome.NameTaken, null, null, DateTime.UtcNow);

    // The files in the order given, which the store keeps.
    private static ProposedMod CreateProposedMod(string name, IReadOnlyList<string> fileNames)
    {
        IEnumerable<ProposedFile> fileQuery =
            from fileName in fileNames
            select new ProposedFile(Path.Combine("C:", "Mods", name, "painting", fileName), fileName, "painting");

        List<ProposedFile> files = fileQuery.ToList();

        ModDraftStart draft = new ModDraftStart { Name = name, Category = "skin", Tags = ["dynamic"] };
        return new ProposedMod(draft, files, null, Path.Combine("C:", "Mods", name), ModLayout.ModDirectory, [ManualReviewReason.NameNotUnique]);
    }
}
