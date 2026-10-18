using AzurLaneModManager.DesktopApp.Tests.Support;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Mods;

namespace AzurLaneModManager.DesktopApp.Uploads.Data.Tests;

public sealed class FailedUploadStoreTests
{
    [Fact]
    public async Task KeepsAFailedUploadWithItsProposalAndFilesInTheirOrderAfterARestart()
    {
        await using FailedUploadFixture fixture = new FailedUploadFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        FailedUpload failedUpload = CreateFailedUpload("Takao - Bunny", ["gaoxiong_4_tex", "gaoxiong_4"]);

        await fixture.CreateStore().SaveAsync([failedUpload], [], cancellationToken);
        FailedUpload kept = Assert.Single(await fixture.CreateStore().GetFailedUploadsAsync(cancellationToken));

        Assert.Equal(failedUpload.Id, kept.Id);
        Assert.Equal(ModUploadOutcome.NameTaken, kept.Outcome);
        Assert.Equal("Takao - Bunny", kept.ProposedMod.ModDraft.Name);
        Assert.Equal(["dynamic"], kept.ProposedMod.ModDraft.Tags);
        Assert.Equal([ManualReviewReason.NameNotUnique], kept.ProposedMod.ManualReviewReasons);
        Assert.Equal(["gaoxiong_4_tex", "gaoxiong_4"], kept.ProposedMod.Files.Select(file => file.FileName));
        Assert.Equal("AssetBundles/painting/gaoxiong_4_tex", kept.ProposedMod.Files[0].TargetPath);
    }

    [Fact]
    public async Task UpdatesAFailedUploadThatFailsAgainInItsPlace()
    {
        await using FailedUploadFixture fixture = new FailedUploadFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        FailedUpload failedUpload = CreateFailedUpload("Takao - Bunny", ["gaoxiong_4"]);
        await fixture.CreateStore().SaveAsync([failedUpload], [], cancellationToken);
        FailedUpload stored = Assert.Single(await fixture.CreateStore().GetFailedUploadsAsync(cancellationToken));
        stored.ProposedMod.ModDraft.Name = "Takao - Renamed";
        FailedUpload failedAgain = new FailedUpload(stored.Id, stored.ProposedMod, isChecked: true, null, ModUploadOutcome.FileUnreadable, null, DateTime.UtcNow);

        await fixture.CreateStore().SaveAsync([failedAgain], [], cancellationToken);
        FailedUpload kept = Assert.Single(await fixture.CreateStore().GetFailedUploadsAsync(cancellationToken));

        Assert.Equal(failedUpload.Id, kept.Id);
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

        await fixture.CreateStore().RemoveAsync(atago.Id, cancellationToken);
        FailedUpload kept = Assert.Single(await fixture.CreateStore().GetFailedUploadsAsync(cancellationToken));

        Assert.Equal(takao.Id, kept.Id);
        Assert.Equal(["gaoxiong_4"], kept.ProposedMod.Files.Select(file => file.FileName));
    }

    [Fact]
    public async Task ForgetsTheDraftAFailedUploadLeftOnceItWasDropped()
    {
        await using FailedUploadFixture fixture = new FailedUploadFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        FailedUpload failedUpload = new FailedUpload(Guid.NewGuid(), CreateProposedMod("Takao - Bunny", ["gaoxiong_4"]), false, null, ModUploadOutcome.Failed, Guid.NewGuid(), DateTime.UtcNow);
        await fixture.CreateStore().SaveAsync([failedUpload], [], cancellationToken);

        await fixture.CreateStore().ClearLeftDraftAsync(failedUpload.Id, cancellationToken);

        Assert.Null(Assert.Single(await fixture.CreateStore().GetFailedUploadsAsync(cancellationToken)).LeftDraftId);
    }

    private static FailedUpload CreateFailedUpload(string name, IReadOnlyList<string> fileNames) =>
        new FailedUpload(Guid.NewGuid(), CreateProposedMod(name, fileNames), false, null, ModUploadOutcome.NameTaken, null, DateTime.UtcNow);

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
