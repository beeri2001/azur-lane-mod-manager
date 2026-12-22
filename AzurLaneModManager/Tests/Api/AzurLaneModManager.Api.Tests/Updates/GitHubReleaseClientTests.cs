using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AzurLaneModManager.Api.Updates;
using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Api.Tests.Updates;

public sealed class GitHubReleaseClientTests
{
    private const string Repository = "owner/suite";
    private const string ReleaseCommit = "1111111111111111111111111111111111111111";
    private const string OtherCommit = "2222222222222222222222222222222222222222";
    private const string ZipName = "AzurLaneModManager-desktop-and-api-win-x64.zip";
    private const string ApkName = "AzurLaneModManager.apk";
    private const string ZipDigest = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
    private const string ApkDigest = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";
    private const string FileListName = "release-files.json";
    private const string DownloadPath = "owner/suite/releases/download/v1.0/";
    private const string DownloadAddress = "https://github.com/" + DownloadPath;

    private readonly FakeGitHub _gitHub = new FakeGitHub();

    [Fact]
    public async Task ReadsTheFilesTheReleasesFileListNames()
    {
        string fileList = FileList([ListedFile(ReleaseFileKinds.DesktopAndApiWindowsX64, ZipName, 1000, ZipDigest.ToUpperInvariant()), ListedFile(ReleaseFileKinds.AndroidArm64AndX64, ApkName, 2000, ApkDigest)]);
        AnswerRelease(fileList, Asset(ZipName, 1000, Digest(ZipDigest)), Asset(ApkName, 2000, Digest(ApkDigest)));

        GitHubRelease release = await FindReleaseAsync();

        Assert.Equal("v1.0", release.Info.Tag);
        Assert.Equal([ReleaseFileKinds.AndroidArm64AndX64, ReleaseFileKinds.DesktopAndApiWindowsX64], release.Files.Keys.Order());
        GitHubReleaseFile zip = release.Files[ReleaseFileKinds.DesktopAndApiWindowsX64];
        Assert.Equal((ZipName, 1000L, new Uri(DownloadAddress + ZipName), ZipDigest), (zip.Name, zip.Size, zip.DownloadAddress, zip.Sha256));
        GitHubReleaseFile apk = release.Files[ReleaseFileKinds.AndroidArm64AndX64];
        Assert.Equal((ApkName, 2000L, new Uri(DownloadAddress + ApkName), ApkDigest), (apk.Name, apk.Size, apk.DownloadAddress, apk.Sha256));
    }

    // Every mod server offers the Linux files too, whatever system it runs on.
    [Theory]
    [InlineData(ReleaseFileKinds.ApiLinuxArm64, "AzurLaneModManager-api-linux-arm64.tar.gz")]
    [InlineData(ReleaseFileKinds.ApiLinuxX64, "AzurLaneModManager-api-linux-x64.tar.gz")]
    public async Task ReadsTheLinuxFilesTheReleasesFileListNames(string kind, string name)
    {
        string fileList = FileList([ListedFile(ReleaseFileKinds.DesktopAndApiWindowsX64, ZipName, 1000, ZipDigest), ListedFile(kind, name, 2000, ApkDigest)]);
        AnswerRelease(fileList, Asset(ZipName, 1000, Digest(ZipDigest)), Asset(name, 2000, Digest(ApkDigest)));

        GitHubRelease release = await FindReleaseAsync();

        Assert.Equal(new[] { kind, ReleaseFileKinds.DesktopAndApiWindowsX64 }.Order(), release.Files.Keys.Order());
        Assert.Equal((name, 2000L, ApkDigest), (release.Files[kind].Name, release.Files[kind].Size, release.Files[kind].Sha256));
    }

    // GitHub gives digests only for files uploaded since it started to; the list's own digests are enough.
    [Fact]
    public async Task FindsTheFilesWithoutGitHubsDigests()
    {
        string fileList = FileList([ListedFile(ReleaseFileKinds.DesktopAndApiWindowsX64, ZipName, 1000, ZipDigest)]);
        AnswerReleaseWithFileListDigest(fileList, "null", Asset(ZipName, 1000, "null"));

        GitHubRelease release = await FindReleaseAsync();

        Assert.Equal([ReleaseFileKinds.DesktopAndApiWindowsX64], release.Files.Keys);
    }

    [Fact]
    public async Task AReleaseWithoutAFileListHasNoFiles()
    {
        AnswerReleaseWithAssets(Asset(ZipName, 1000, Digest(ZipDigest)));

        GitHubRelease release = await FindReleaseAsync();

        Assert.Empty(release.Files);
    }

    [Fact]
    public async Task AFileListThatCannotBeDownloadedGivesNoFiles()
    {
        AnswerReleaseWithAssets(Asset(FileListName, 100, "null"), Asset(ZipName, 1000, Digest(ZipDigest)));

        GitHubRelease release = await FindReleaseAsync();

        Assert.Empty(release.Files);
    }

    // A download host that fails now may answer later, so the lookup fails as when GitHub fails, and is tried again soon.
    [Fact]
    public async Task AFileListDownloadThatFailsIsAGitHubFailure()
    {
        string fileList = FileList([ListedFile(ReleaseFileKinds.DesktopAndApiWindowsX64, ZipName, 1000, ZipDigest)]);
        AnswerRelease(fileList, Asset(ZipName, 1000, Digest(ZipDigest)));
        _gitHub.Answer(DownloadPath + FileListName, HttpStatusCode.ServiceUnavailable, "");
        GitHubReleaseClient client = new GitHubReleaseClient(new FakeHttpClientFactory(new HttpClient(_gitHub)));

        await Assert.ThrowsAsync<HttpRequestException>(() => client.FindLatestReleaseAsync(Repository, TestContext.Current.CancellationToken));
    }

    // An answer that is not an object, as a captive portal may give, is not GitHub's.
    [Fact]
    public async Task AReleaseThatIsNotAnObjectIsNotGitHubsAnswer()
    {
        _gitHub.Answer($"repos/{Repository}/releases/latest", HttpStatusCode.OK, "[]");
        GitHubReleaseClient client = new GitHubReleaseClient(new FakeHttpClientFactory(new HttpClient(_gitHub)));

        await Assert.ThrowsAsync<JsonException>(() => client.FindLatestReleaseAsync(Repository, TestContext.Current.CancellationToken));
    }

    // A GitHub that fails, or refuses for a while (a rate limit), may answer later: the lookup fails, and the mod server keeps offering the release it knows.
    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    public async Task AReleaseGitHubFailsToGiveIsAGitHubFailure(HttpStatusCode status)
    {
        _gitHub.Answer($"repos/{Repository}/releases/latest", status, """{"message":"API rate limit exceeded"}""");
        GitHubReleaseClient client = new GitHubReleaseClient(new FakeHttpClientFactory(new HttpClient(_gitHub)));

        await Assert.ThrowsAsync<HttpRequestException>(() => client.FindLatestReleaseAsync(Repository, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ARepositoryCheckThatFailsIsAGitHubFailure()
    {
        _gitHub.Answer($"repos/{Repository}/releases/latest", HttpStatusCode.NotFound, "{}");
        _gitHub.Answer($"repos/{Repository}", HttpStatusCode.TooManyRequests, "{}");
        GitHubReleaseClient client = new GitHubReleaseClient(new FakeHttpClientFactory(new HttpClient(_gitHub)));

        await Assert.ThrowsAsync<HttpRequestException>(() => client.FindLatestReleaseAsync(Repository, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ATagCommitGitHubFailsToGiveIsAGitHubFailure()
    {
        AnswerReleaseWithAssets();
        _gitHub.Answer($"repos/{Repository}/commits/v1.0", HttpStatusCode.ServiceUnavailable, "{}");
        GitHubReleaseClient client = new GitHubReleaseClient(new FakeHttpClientFactory(new HttpClient(_gitHub)));

        await Assert.ThrowsAsync<HttpRequestException>(() => client.FindLatestReleaseAsync(Repository, TestContext.Current.CancellationToken));
    }

    // A tag GitHub does not have is not a failure that passes: the release cannot be compared with, so it is not found.
    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.UnprocessableEntity)]
    public async Task AReleaseWhoseTagCommitIsMissingIsUnreachable(HttpStatusCode status)
    {
        AnswerReleaseWithAssets();
        _gitHub.Answer($"repos/{Repository}/commits/v1.0", status, "{}");
        GitHubReleaseClient client = new GitHubReleaseClient(new FakeHttpClientFactory(new HttpClient(_gitHub)));

        (ReleaseLookup lookup, GitHubRelease? release) = await client.FindLatestReleaseAsync(Repository, TestContext.Current.CancellationToken);

        Assert.Equal(ReleaseLookup.Unreachable, lookup);
        Assert.Null(release);
    }

    // A list saved by an editor that starts it with a byte order mark is still read.
    [Fact]
    public async Task AFileListWithAByteOrderMarkIsRead()
    {
        string fileList = "\uFEFF" + FileList([ListedFile(ReleaseFileKinds.DesktopAndApiWindowsX64, ZipName, 1000, ZipDigest)]);
        AnswerRelease(fileList, Asset(ZipName, 1000, Digest(ZipDigest)));

        GitHubRelease release = await FindReleaseAsync();

        Assert.Equal([ReleaseFileKinds.DesktopAndApiWindowsX64], release.Files.Keys);
    }

    [Fact]
    public async Task AFileListLargerThanItsSizeSaysIsRefused()
    {
        string fileList = FileList([ListedFile(ReleaseFileKinds.DesktopAndApiWindowsX64, ZipName, 1000, ZipDigest)]) + new string(' ', 100_000);
        _gitHub.Answer(DownloadPath + FileListName, HttpStatusCode.OK, fileList);
        AnswerReleaseWithAssets(Asset(FileListName, 100, "null"), Asset(ZipName, 1000, Digest(ZipDigest)));

        GitHubRelease release = await FindReleaseAsync();

        Assert.Empty(release.Files);
    }

    [Fact]
    public async Task AFileListThatIsNotDownloadedOverHttpsIsRefused()
    {
        string fileList = FileList([ListedFile(ReleaseFileKinds.DesktopAndApiWindowsX64, ZipName, 1000, ZipDigest)]);
        _gitHub.Answer(DownloadPath + FileListName, HttpStatusCode.OK, fileList);
        AnswerReleaseWithAssets(Asset(FileListName, Encoding.UTF8.GetByteCount(fileList), "null", "http://github.com/" + DownloadPath), Asset(ZipName, 1000, Digest(ZipDigest)));

        GitHubRelease release = await FindReleaseAsync();

        Assert.Empty(release.Files);
    }

    // The fake GitHub of a debug build may answer over http; it offers its files over http too.
    [Fact]
    public async Task AClientThatAllowsHttpOffersFilesOverHttp()
    {
        string fileList = FileList([ListedFile(ReleaseFileKinds.DesktopAndApiWindowsX64, ZipName, 1000, ZipDigest)]);
        _gitHub.Answer(DownloadPath + FileListName, HttpStatusCode.OK, fileList);
        string httpAddress = "http://localhost/" + DownloadPath;
        AnswerReleaseWithAssets(Asset(FileListName, Encoding.UTF8.GetByteCount(fileList), "null", httpAddress), Asset(ZipName, 1000, Digest(ZipDigest), httpAddress));

        GitHubRelease release = await FindReleaseAsync(allowsHttp: true);

        Assert.Equal(new Uri(httpAddress + ZipName), release.Files[ReleaseFileKinds.DesktopAndApiWindowsX64].DownloadAddress);
    }

    // A list copied from an older release would offer that release's files as this one's.
    [Fact]
    public async Task AFileListOfAnotherCommitIsRefused()
    {
        string fileList = FileList([ListedFile(ReleaseFileKinds.DesktopAndApiWindowsX64, ZipName, 1000, ZipDigest)], commit: OtherCommit);
        AnswerRelease(fileList, Asset(ZipName, 1000, Digest(ZipDigest)));

        GitHubRelease release = await FindReleaseAsync();

        Assert.Empty(release.Files);
    }

    [Fact]
    public async Task AFileListOfANewerFormatIsRefused()
    {
        string fileList = FileList([ListedFile(ReleaseFileKinds.DesktopAndApiWindowsX64, ZipName, 1000, ZipDigest)], format: 2);
        AnswerRelease(fileList, Asset(ZipName, 1000, Digest(ZipDigest)));

        GitHubRelease release = await FindReleaseAsync();

        Assert.Empty(release.Files);
    }

    [Fact]
    public async Task AFileListThatDoesNotMatchGitHubsDigestIsRefused()
    {
        string fileList = FileList([ListedFile(ReleaseFileKinds.DesktopAndApiWindowsX64, ZipName, 1000, ZipDigest)]);
        AnswerReleaseWithFileListDigest(fileList, Digest(ApkDigest), Asset(ZipName, 1000, Digest(ZipDigest)));

        GitHubRelease release = await FindReleaseAsync();

        Assert.Empty(release.Files);
    }

    [Fact]
    public async Task AFileListThatIsNotJsonIsRefusedButTheReleaseIsFound()
    {
        AnswerRelease("not a list", Asset(ZipName, 1000, Digest(ZipDigest)));

        GitHubRelease release = await FindReleaseAsync();

        Assert.Empty(release.Files);
    }

    // The list is small; a large file under its name is not downloaded at all.
    [Fact]
    public async Task ALargeFileListIsNotDownloaded()
    {
        AnswerReleaseWithAssets(Asset(FileListName, 10_000_000, "null"), Asset(ZipName, 1000, Digest(ZipDigest)));

        GitHubRelease release = await FindReleaseAsync();

        Assert.Empty(release.Files);
        Assert.DoesNotContain(DownloadPath + FileListName, _gitHub.RequestedPaths);
    }

    [Fact]
    public async Task AFileWhoseDigestDisagreesWithTheListIsLeftOut()
    {
        string fileList = FileList([ListedFile(ReleaseFileKinds.DesktopAndApiWindowsX64, ZipName, 1000, ZipDigest), ListedFile(ReleaseFileKinds.AndroidArm64AndX64, ApkName, 2000, ApkDigest)]);
        AnswerRelease(fileList, Asset(ZipName, 1000, Digest(ApkDigest)), Asset(ApkName, 2000, Digest(ApkDigest)));

        GitHubRelease release = await FindReleaseAsync();

        Assert.Equal([ReleaseFileKinds.AndroidArm64AndX64], release.Files.Keys);
    }

    [Fact]
    public async Task AFileWhoseSizeDisagreesWithTheListIsLeftOut()
    {
        string fileList = FileList([ListedFile(ReleaseFileKinds.DesktopAndApiWindowsX64, ZipName, 1000, ZipDigest), ListedFile(ReleaseFileKinds.AndroidArm64AndX64, ApkName, 2000, ApkDigest)]);
        AnswerRelease(fileList, Asset(ZipName, 999, Digest(ZipDigest)), Asset(ApkName, 2000, Digest(ApkDigest)));

        GitHubRelease release = await FindReleaseAsync();

        Assert.Equal([ReleaseFileKinds.AndroidArm64AndX64], release.Files.Keys);
    }

    [Fact]
    public async Task AFileTheReleaseDoesNotHaveIsLeftOut()
    {
        string fileList = FileList([ListedFile(ReleaseFileKinds.DesktopAndApiWindowsX64, ZipName, 1000, ZipDigest), ListedFile(ReleaseFileKinds.AndroidArm64AndX64, ApkName, 2000, ApkDigest)]);
        AnswerRelease(fileList, Asset(ApkName, 2000, Digest(ApkDigest)));

        GitHubRelease release = await FindReleaseAsync();

        Assert.Equal([ReleaseFileKinds.AndroidArm64AndX64], release.Files.Keys);
    }

    [Fact]
    public async Task AFileThatIsNotDownloadedOverHttpsIsLeftOut()
    {
        string fileList = FileList([ListedFile(ReleaseFileKinds.DesktopAndApiWindowsX64, ZipName, 1000, ZipDigest), ListedFile(ReleaseFileKinds.AndroidArm64AndX64, ApkName, 2000, ApkDigest)]);
        AnswerRelease(fileList, Asset(ZipName, 1000, Digest(ZipDigest), "http://github.com/" + DownloadPath), Asset(ApkName, 2000, Digest(ApkDigest)));

        GitHubRelease release = await FindReleaseAsync();

        Assert.Equal([ReleaseFileKinds.AndroidArm64AndX64], release.Files.Keys);
    }

    [Theory]
    [InlineData("""{"sha512":"aaaa"}""")]
    [InlineData("""{"sha256":"not-a-digest"}""")]
    public async Task AFileWithoutASha256DigestInTheListIsLeftOut(string hashes)
    {
        string zip = $$"""{{Quoted(ReleaseFileKinds.DesktopAndApiWindowsX64)}}:{"name":"{{ZipName}}","size":1000,"hashes":{{hashes}}}""";
        string fileList = FileList([zip, ListedFile(ReleaseFileKinds.AndroidArm64AndX64, ApkName, 2000, ApkDigest)]);
        AnswerRelease(fileList, Asset(ZipName, 1000, Digest(ZipDigest)), Asset(ApkName, 2000, Digest(ApkDigest)));

        GitHubRelease release = await FindReleaseAsync();

        Assert.Equal([ReleaseFileKinds.AndroidArm64AndX64], release.Files.Keys);
    }

    // A later version may offer kinds this one cannot install; it leaves them alone.
    [Fact]
    public async Task AKindThisVersionDoesNotKnowIsLeftOut()
    {
        string fileList = FileList([ListedFile("a-kind-of-a-later-version", "AzurLaneModManager-a-kind-of-a-later-version.zip", 500, ApkDigest), ListedFile(ReleaseFileKinds.DesktopAndApiWindowsX64, ZipName, 1000, ZipDigest)]);
        AnswerRelease(fileList, Asset("AzurLaneModManager-a-kind-of-a-later-version.zip", 500, Digest(ApkDigest)), Asset(ZipName, 1000, Digest(ZipDigest)));

        GitHubRelease release = await FindReleaseAsync();

        Assert.Equal([ReleaseFileKinds.DesktopAndApiWindowsX64], release.Files.Keys);
    }

    private static string Quoted(string text) =>
        $"\"{text}\"";

    private static string Digest(string sha256) =>
        Quoted("sha256:" + sha256);

    private static string Asset(string name, long size, string digest, string downloadAddress = DownloadAddress) =>
        $$"""{"name":"{{name}}","size":{{size}},"browser_download_url":"{{downloadAddress}}{{name}}","digest":{{digest}}}""";

    private static string ListedFile(string kind, string name, long size, string sha256) =>
        $$$"""{{{Quoted(kind)}}}:{"name":"{{{name}}}","size":{{{size}}},"hashes":{"sha256":"{{{sha256}}}"}}""";

    private static string FileList(string[] files, string commit = ReleaseCommit, int format = 1) =>
        $$$"""{"format":{{{format}}},"commit":"{{{commit}}}","files":{{{{string.Join(",", files)}}}}}""";

    // The release with its file list as an asset, which GitHub gives the list's own digest for unless one is passed.
    private void AnswerRelease(string fileList, params string[] assets) =>
        AnswerReleaseWithFileListDigest(fileList, Digest(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(fileList)))), assets);

    private void AnswerReleaseWithFileListDigest(string fileList, string fileListDigest, params string[] assets)
    {
        _gitHub.Answer(DownloadPath + FileListName, HttpStatusCode.OK, fileList);
        AnswerReleaseWithAssets([Asset(FileListName, Encoding.UTF8.GetByteCount(fileList), fileListDigest), .. assets]);
    }

    private void AnswerReleaseWithAssets(params string[] assets)
    {
        _gitHub.Answer($"repos/{Repository}/releases/latest", HttpStatusCode.OK,
            $$"""{"tag_name":"v1.0","name":"First release","html_url":"https://github.com/owner/suite/releases/tag/v1.0","assets":[{{string.Join(",", assets)}}]}""");
        _gitHub.Answer($"repos/{Repository}/commits/v1.0", HttpStatusCode.OK, $$"""{"sha":"{{ReleaseCommit}}"}""");
    }

    private async Task<GitHubRelease> FindReleaseAsync(bool allowsHttp = false)
    {
        GitHubReleaseClient client = new GitHubReleaseClient(new FakeHttpClientFactory(new HttpClient(_gitHub)), allowsHttp: allowsHttp);

        (ReleaseLookup lookup, GitHubRelease? release) = await client.FindLatestReleaseAsync(Repository, TestContext.Current.CancellationToken);

        Assert.Equal(ReleaseLookup.Found, lookup);
        Assert.NotNull(release);
        return release;
    }
}
