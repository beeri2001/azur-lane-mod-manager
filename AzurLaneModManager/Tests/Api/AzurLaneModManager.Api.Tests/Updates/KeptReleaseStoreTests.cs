using System.Text.Json;
using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.Api.Updates;
using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Api.Tests.Updates;

public sealed class KeptReleaseStoreTests : IDisposable
{
    private const string ReleaseCommit = "1111111111111111111111111111111111111111";
    private const string OldCommit = "2222222222222222222222222222222222222222";
    private const string ZipDigest = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
    private const string KeptFileName = "latest-release.json";

    private readonly TemporaryDirectory _directory = new TemporaryDirectory();

    private string UpdatesDirectory => Path.Combine(_directory.Path, "Updates");

    [Fact]
    public async Task ReadsBackTheSavedRelease()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        DateTimeOffset foundAt = new DateTimeOffset(2026, 11, 17, 12, 0, 0, TimeSpan.Zero);
        KeptRelease saved = new KeptRelease(
            new ReleaseInfo { Tag = "v1.0", Name = "First release", Commit = ReleaseCommit, PageUrl = "https://github.com/owner/suite/releases/tag/v1.0", PublishedAt = foundAt.AddDays(-1) },
            new Dictionary<string, GitHubReleaseFile>
            {
                [ReleaseFileKinds.DesktopAndApiWindowsX64] = new GitHubReleaseFile("AzurLaneModManager-desktop-and-api-win-x64.zip", 1000, new Uri("https://github.com/owner/suite/releases/download/v1.0/AzurLaneModManager-desktop-and-api-win-x64.zip"), ZipDigest)
            },
            foundAt,
            new Dictionary<string, BuildFreshness> { [OldCommit] = BuildFreshness.Outdated });

        await CreateStore().SaveAsync(saved, cancellationToken);
        KeptRelease? read = await CreateStore().ReadAsync(cancellationToken);

        Assert.NotNull(read);
        Assert.Equal(("v1.0", "First release", ReleaseCommit, "https://github.com/owner/suite/releases/tag/v1.0", foundAt.AddDays(-1)), (read.Info.Tag, read.Info.Name, read.Info.Commit, read.Info.PageUrl, read.Info.PublishedAt));
        GitHubReleaseFile zip = Assert.Single(read.Files, file => file.Key == ReleaseFileKinds.DesktopAndApiWindowsX64).Value;
        GitHubReleaseFile savedZip = saved.Files[ReleaseFileKinds.DesktopAndApiWindowsX64];
        Assert.Equal((savedZip.Name, savedZip.Size, savedZip.DownloadAddress, savedZip.Sha256), (zip.Name, zip.Size, zip.DownloadAddress, zip.Sha256));
        Assert.Equal(foundAt, read.FoundAt);
        Assert.Equal(BuildFreshness.Outdated, Assert.Single(read.Comparisons, comparison => comparison.Key == OldCommit).Value);
    }

    [Fact]
    public async Task WithoutASavedReleaseThereIsNone() =>
        Assert.Null(await CreateStore().ReadAsync(TestContext.Current.CancellationToken));

    // A later version may save the release in a way this version does not know.
    [Fact]
    public async Task AReleaseSavedInANewerFormatIsNotRead()
    {
        Directory.CreateDirectory(UpdatesDirectory);
        await File.WriteAllTextAsync(Path.Combine(UpdatesDirectory, KeptFileName), """{"format":2}""", TestContext.Current.CancellationToken);

        Assert.Null(await CreateStore().ReadAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ABrokenFileIsRefused()
    {
        Directory.CreateDirectory(UpdatesDirectory);
        await File.WriteAllTextAsync(Path.Combine(UpdatesDirectory, KeptFileName), """{"format":1,"release":""", TestContext.Current.CancellationToken);

        await Assert.ThrowsAnyAsync<JsonException>(() => CreateStore().ReadAsync(TestContext.Current.CancellationToken));
    }

    // A file edited by hand may give null where a value belongs.
    [Theory]
    [InlineData("""{"format":1,"foundAt":"2026-11-17T12:00:00+00:00","release":{"tag":"v1.0","name":"v1.0","commit":"1111111","pageUrl":"https://github.com/"},"files":null,"comparisons":{}}""")]
    [InlineData("""{"format":1,"foundAt":"2026-11-17T12:00:00+00:00","release":{"tag":"v1.0","name":"v1.0","commit":"1111111","pageUrl":"https://github.com/"},"files":{},"comparisons":null}""")]
    [InlineData("""{"format":1,"foundAt":"2026-11-17T12:00:00+00:00","release":{"tag":"v1.0","name":"v1.0","commit":null,"pageUrl":"https://github.com/"},"files":{},"comparisons":{}}""")]
    [InlineData("""{"format":1,"foundAt":"2026-11-17T12:00:00+00:00","release":{"tag":"v1.0","name":"v1.0","commit":"1111111","pageUrl":"https://github.com/"},"files":{"kind":{"name":null}},"comparisons":{}}""")]
    public async Task AFileWithNullsIsRefused(string json)
    {
        Directory.CreateDirectory(UpdatesDirectory);
        await File.WriteAllTextAsync(Path.Combine(UpdatesDirectory, KeptFileName), json, TestContext.Current.CancellationToken);

        await Assert.ThrowsAnyAsync<JsonException>(() => CreateStore().ReadAsync(TestContext.Current.CancellationToken));
    }

    // The digest names the downloaded file, so a file edited by hand cannot point the Api at another path with it.
    [Theory]
    [InlineData("../../catalog.db")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    [InlineData("aaaa")]
    public async Task AFileWhoseDigestIsNotASha256DigestIsRefused(string sha256)
    {
        Directory.CreateDirectory(UpdatesDirectory);
        string json = $$$"""{"format":1,"foundAt":"2026-11-17T12:00:00+00:00","release":{"tag":"v1.0","name":"v1.0","commit":"1111111","pageUrl":"https://github.com/"},"files":{"kind":{"name":"x.zip","size":1,"downloadAddress":"https://github.com/x.zip","sha256":"{{{sha256}}}"}},"comparisons":{}}""";
        await File.WriteAllTextAsync(Path.Combine(UpdatesDirectory, KeptFileName), json, TestContext.Current.CancellationToken);

        await Assert.ThrowsAnyAsync<JsonException>(() => CreateStore().ReadAsync(TestContext.Current.CancellationToken));
    }

    // The file is written next to its place first and then moved there, so a save that stops halfway leaves the earlier release as it was.
    [Fact]
    public async Task SavingReplacesTheEarlierReleaseAndLeavesOnlyItsFile()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        KeptReleaseStore store = CreateStore();

        await store.SaveAsync(CreateRelease("v1.0"), cancellationToken);
        await store.SaveAsync(CreateRelease("v1.1"), cancellationToken);
        KeptRelease? read = await store.ReadAsync(cancellationToken);

        Assert.Equal("v1.1", read?.Info.Tag);
        Assert.Equal([KeptFileName], Directory.GetFiles(UpdatesDirectory).Select(Path.GetFileName));
    }

    [Fact]
    public async Task ADeletedReleaseIsGone()
    {
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        KeptReleaseStore store = CreateStore();

        await store.SaveAsync(CreateRelease("v1.0"), cancellationToken);
        store.Delete();
        store.Delete();

        Assert.Null(await store.ReadAsync(cancellationToken));
    }

    public void Dispose() =>
        _directory.Dispose();

    private static KeptRelease CreateRelease(string tag) =>
        new KeptRelease(
            new ReleaseInfo { Tag = tag, Name = tag, Commit = ReleaseCommit, PageUrl = "https://github.com/owner/suite/releases/tag/" + tag },
            new Dictionary<string, GitHubReleaseFile>(),
            new DateTimeOffset(2026, 11, 17, 12, 0, 0, TimeSpan.Zero),
            new Dictionary<string, BuildFreshness>());

    private KeptReleaseStore CreateStore() =>
        new KeptReleaseStore(
            new StorageLocations(
                Path.Combine(_directory.Path, "catalog.db"),
                Path.Combine(_directory.Path, "ModLibrary"),
                Path.Combine(_directory.Path, "ships.db"),
                Path.Combine(_directory.Path, "characters.db"),
                UpdatesDirectory,
                Path.Combine(_directory.Path, "GameFileImport")));
}
