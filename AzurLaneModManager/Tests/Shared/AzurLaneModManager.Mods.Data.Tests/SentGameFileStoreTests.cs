using AzurLaneModManager.Mods.Install;
using AzurLaneModManager.Tests.Support.Catalogs;

namespace AzurLaneModManager.Mods.Data.Tests;

public sealed class SentGameFileStoreTests
{
    private const string PaintingPath = "AssetBundles/painting/test_1";
    private const string FacePath = "AssetBundles/paintingface/test_1";
    private static readonly DateTime WrittenAt = new DateTime(2026, 11, 30, 18, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task KeepsWhatWasSent()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        await fixture.SentGameFileStore.SaveAsync([BuildFile(PaintingPath, 10, "aa"), BuildFile(FacePath, 20, "bb")], cancellationToken);
        IReadOnlyList<SentGameFile> files = await fixture.SentGameFileStore.GetSentFilesAsync(cancellationToken);

        Assert.Equal(2, files.Count);
        SentGameFile painting = files.Single(file => file.TargetPath == PaintingPath);
        Assert.Equal(10, painting.ContentLength);
        Assert.Equal(WrittenAt, painting.LastWriteTimeUtc);
        Assert.Equal("aa", painting.ContentHash);
    }

    [Fact]
    public async Task AFileSentAgainReplacesWhatWasRecordedForItsPath()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await fixture.SentGameFileStore.SaveAsync([BuildFile(PaintingPath, 10, "aa")], cancellationToken);

        await fixture.SentGameFileStore.SaveAsync([BuildFile(PaintingPath, 30, "cc")], cancellationToken);
        IReadOnlyList<SentGameFile> files = await fixture.SentGameFileStore.GetSentFilesAsync(cancellationToken);

        SentGameFile file = Assert.Single(files);
        Assert.Equal(30, file.ContentLength);
        Assert.Equal("cc", file.ContentHash);
    }

    [Fact]
    public async Task CountsTheSentFiles()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        int before = await fixture.SentGameFileStore.CountAsync(cancellationToken);

        await fixture.SentGameFileStore.SaveAsync([BuildFile(PaintingPath, 10, "aa"), BuildFile(FacePath, 20, "bb")], cancellationToken);

        Assert.Equal(0, before);
        Assert.Equal(2, await fixture.SentGameFileStore.CountAsync(cancellationToken));
    }

    [Fact]
    public async Task ClearingForgetsEverySentFile()
    {
        await using ModCatalogFixture fixture = new ModCatalogFixture();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        await fixture.SentGameFileStore.SaveAsync([BuildFile(PaintingPath, 10, "aa"), BuildFile(FacePath, 20, "bb")], cancellationToken);

        await fixture.SentGameFileStore.ClearAsync(cancellationToken);

        Assert.Empty(await fixture.SentGameFileStore.GetSentFilesAsync(cancellationToken));
    }

    private static SentGameFile BuildFile(string targetPath, long length, string hash) =>
        new SentGameFile { TargetPath = targetPath, ContentLength = length, LastWriteTimeUtc = WrittenAt, ContentHash = hash };
}
