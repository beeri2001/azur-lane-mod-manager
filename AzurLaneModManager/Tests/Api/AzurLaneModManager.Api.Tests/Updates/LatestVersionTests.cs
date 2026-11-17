using System.Net;
using AzurLaneModManager.Api.FetchableResources;
using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.Api.Updates;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Requests.Versions;
using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;

namespace AzurLaneModManager.Api.Tests.Updates;

public sealed class LatestVersionTests : IDisposable
{
    private const string Repository = "owner/suite";
    private const string ReleaseCommit = "1111111111111111111111111111111111111111";
    private const string OldCommit = "2222222222222222222222222222222222222222";
    private const string NewerCommit = "3333333333333333333333333333333333333333";
    private static readonly TimeSpan CheckInterval = TimeSpan.FromHours(6);

    private readonly AppBuild _appBuild = new AppBuild();
    private readonly FakeGitHub _gitHub = new FakeGitHub();
    private readonly ManualTimeProvider _time = new ManualTimeProvider();
    private readonly TooNewResourceService _tooNewResources = new TooNewResourceService();
    private readonly TemporaryDirectory _directory = new TemporaryDirectory();

    [Fact]
    public async Task TellsTheLatestReleaseAndThatAnOlderBuildIsOutdated()
    {
        AnswerRelease();
        _gitHub.Answer($"repos/{Repository}/compare/{OldCommit}...{ReleaseCommit}", HttpStatusCode.OK, """{"status":"ahead"}""");
        _gitHub.Answer($"repos/{Repository}/compare/{_appBuild.Commit}...{ReleaseCommit}", HttpStatusCode.OK, """{"status":"behind"}""");

        LatestVersion latest = await CreateService().GetAsync(OldCommit, TestContext.Current.CancellationToken);

        Assert.Equal(ReleaseLookup.Found, latest.Lookup);
        Assert.NotNull(latest.Release);
        Assert.Equal(("v1.0", "First release", ReleaseCommit, "https://github.com/owner/suite/releases/tag/v1.0"), (latest.Release.Tag, latest.Release.Name, latest.Release.Commit, latest.Release.PageUrl));
        Assert.Equal(new DateTimeOffset(2026, 10, 21, 12, 0, 0, TimeSpan.Zero), latest.Release.PublishedAt);
        Assert.Equal(BuildFreshness.Outdated, latest.AskedBuild);
        Assert.Equal(BuildFreshness.UpToDate, latest.ApiBuild);
    }

    [Fact]
    public async Task KeepsTheReleaseAndTheComparisonsAndAsksAgainOnlyAfterTheInterval()
    {
        AnswerRelease();
        _gitHub.Answer($"repos/{Repository}/compare/{OldCommit}...{ReleaseCommit}", HttpStatusCode.OK, """{"status":"ahead"}""");
        _gitHub.Answer($"repos/{Repository}/compare/{_appBuild.Commit}...{ReleaseCommit}", HttpStatusCode.OK, """{"status":"behind"}""");
        LatestVersionService service = CreateService();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        await service.GetAsync(OldCommit, cancellationToken);
        int askedFirst = _gitHub.RequestCount;
        await service.GetAsync(OldCommit, cancellationToken);
        int askedAgain = _gitHub.RequestCount;
        _time.Advance(CheckInterval + TimeSpan.FromMinutes(1));
        await service.GetAsync(OldCommit, cancellationToken);

        Assert.Equal(askedFirst, askedAgain);
        Assert.Equal(askedFirst + 2, _gitHub.RequestCount);
    }

    // A private repository is one GitHub does not show without a token.
    [Fact]
    public async Task ARepositoryGitHubDoesNotShowIsUnreachable()
    {
        _gitHub.Answer($"repos/{Repository}/releases/latest", HttpStatusCode.NotFound, "{}");
        _gitHub.Answer($"repos/{Repository}", HttpStatusCode.NotFound, "{}");

        LatestVersion latest = await CreateService().GetAsync(OldCommit, TestContext.Current.CancellationToken);

        Assert.Equal(ReleaseLookup.Unreachable, latest.Lookup);
        Assert.Null(latest.Release);
        Assert.Equal(BuildFreshness.Unknown, latest.ApiBuild);
        Assert.Equal(BuildFreshness.Unknown, latest.AskedBuild);
    }

    // A rate limit, or a commit that is pushed later: GitHub may answer the next time.
    [Fact]
    public async Task AComparisonGitHubRefusedIsAskedAgain()
    {
        AnswerRelease();
        _gitHub.Answer($"repos/{Repository}/compare/{OldCommit}...{ReleaseCommit}", HttpStatusCode.Forbidden, """{"message":"API rate limit exceeded"}""");
        LatestVersionService service = CreateService();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        LatestVersion refused = await service.GetAsync(OldCommit, cancellationToken);
        _gitHub.Answer($"repos/{Repository}/compare/{OldCommit}...{ReleaseCommit}", HttpStatusCode.OK, """{"status":"ahead"}""");
        LatestVersion answered = await service.GetAsync(OldCommit, cancellationToken);

        Assert.Equal(BuildFreshness.Unknown, refused.AskedBuild);
        Assert.Equal(BuildFreshness.Outdated, answered.AskedBuild);
    }

    [Fact]
    public async Task ARepositoryWithoutAReleaseHasNone()
    {
        _gitHub.Answer($"repos/{Repository}/releases/latest", HttpStatusCode.NotFound, "{}");
        _gitHub.Answer($"repos/{Repository}", HttpStatusCode.OK, "{}");

        LatestVersion latest = await CreateService().GetAsync(null, TestContext.Current.CancellationToken);

        Assert.Equal(ReleaseLookup.NoRelease, latest.Lookup);
        Assert.Null(latest.AskedBuild);
    }

    [Theory]
    [InlineData("diverged")]
    [InlineData("something new")]
    public async Task ABuildThatWentAnotherWayIsUnknown(string status)
    {
        AnswerRelease();
        _gitHub.Answer($"repos/{Repository}/compare/{OldCommit}...{ReleaseCommit}", HttpStatusCode.OK, $$"""{"status":"{{status}}"}""");

        LatestVersion latest = await CreateService().GetAsync(OldCommit, TestContext.Current.CancellationToken);

        Assert.Equal(BuildFreshness.Unknown, latest.AskedBuild);
    }

    // The commit goes into a GitHub address, so only a commit is sent on.
    [Theory]
    [InlineData("../../../user")]
    [InlineData("xyz")]
    [InlineData("not-a-commit-at-all")]
    public async Task WhatIsNotACommitIsUnknownWithoutAskingGitHub(string askedCommit)
    {
        AnswerRelease();

        LatestVersion latest = await CreateService().GetAsync(askedCommit, TestContext.Current.CancellationToken);

        Assert.Equal(BuildFreshness.Unknown, latest.AskedBuild);
        Assert.DoesNotContain(_gitHub.RequestedPaths, path => path.Contains(askedCommit, StringComparison.Ordinal));
    }

    [Fact]
    public async Task TellsWhichFetchableResourcesWereTooNewForTheApi()
    {
        LatestVersionService service = CreateService();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        LatestVersion beforeAny = await service.GetAsync(null, cancellationToken);
        _tooNewResources.Record(FetchableResourceNames.Ships, FetchableResourceOutcome.TooNew);
        LatestVersion afterTooNew = await service.GetAsync(null, cancellationToken);

        Assert.Empty(beforeAny.TooNewResources);
        Assert.Equal(new[] { FetchableResourceNames.Ships }, afterTooNew.TooNewResources);
    }

    [Fact]
    public async Task TheApiAnswersTheLatestVersionWithoutReachingGitHubInTests()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);

        using HttpResponseMessage response = await host.SendAsync(new GetLatestVersionRequest(OldCommit));
        LatestVersion latest = await ApiTestHost.ReadJsonAsync<LatestVersion>(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(ReleaseLookup.Unreachable, latest.Lookup);
        Assert.Equal(BuildFreshness.Unknown, latest.AskedBuild);
    }

    // While GitHub cannot be reached, the mod server offers the release GitHub gave last, says when it did, and compares from what GitHub compared with it.
    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    public async Task OffersTheKeptReleaseWhileGitHubCannotBeReached(HttpStatusCode status)
    {
        AnswerRelease();
        _gitHub.Answer($"repos/{Repository}/compare/{OldCommit}...{ReleaseCommit}", HttpStatusCode.OK, """{"status":"ahead"}""");
        LatestVersionService service = CreateService();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        DateTimeOffset foundAt = _time.GetUtcNow();

        LatestVersion found = await service.GetAsync(OldCommit, cancellationToken);
        _gitHub.Answer($"repos/{Repository}/releases/latest", status, """{"message":"API rate limit exceeded"}""");
        _time.Advance(CheckInterval + TimeSpan.FromMinutes(1));
        LatestVersion kept = await service.GetAsync(OldCommit, cancellationToken);

        Assert.Null(found.KeptReleaseFoundAt);
        Assert.Equal(ReleaseLookup.Found, kept.Lookup);
        Assert.Equal(("v1.0", ReleaseCommit), (kept.Release?.Tag, kept.Release?.Commit));
        Assert.Equal(foundAt, kept.KeptReleaseFoundAt);
        Assert.Equal(BuildFreshness.Outdated, kept.AskedBuild);
    }

    [Fact]
    public async Task WithoutAKeptReleaseAGitHubThatCannotBeReachedIsUnreachable()
    {
        _gitHub.Answer($"repos/{Repository}/releases/latest", HttpStatusCode.ServiceUnavailable, "{}");

        LatestVersion latest = await CreateService().GetAsync(OldCommit, TestContext.Current.CancellationToken);

        Assert.Equal(ReleaseLookup.Unreachable, latest.Lookup);
        Assert.Null(latest.Release);
        Assert.Null(latest.KeptReleaseFoundAt);
    }

    // Asking GitHub to compare while it cannot be reached would only wait for it again.
    [Fact]
    public async Task WhileGitHubCannotBeReachedOnlyTheReleasesOwnCommitAndTheKeptComparisonsAreKnown()
    {
        AnswerRelease();
        LatestVersionService service = CreateService();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        await service.GetAsync(null, cancellationToken);
        _gitHub.Answer($"repos/{Repository}/releases/latest", HttpStatusCode.ServiceUnavailable, "{}");
        _gitHub.Answer($"repos/{Repository}/compare/{OldCommit}...{ReleaseCommit}", HttpStatusCode.OK, """{"status":"ahead"}""");
        _time.Advance(CheckInterval + TimeSpan.FromMinutes(1));
        LatestVersion neverCompared = await service.GetAsync(OldCommit, cancellationToken);
        LatestVersion ownCommit = await service.GetAsync(ReleaseCommit, cancellationToken);

        Assert.Equal(BuildFreshness.Unknown, neverCompared.AskedBuild);
        Assert.Equal(BuildFreshness.UpToDate, ownCommit.AskedBuild);
        Assert.DoesNotContain($"repos/{Repository}/compare/{OldCommit}...{ReleaseCommit}", _gitHub.RequestedPaths);
    }

    [Fact]
    public async Task TheKeptReleaseIsReadAgainAfterARestart()
    {
        AnswerRelease();
        _gitHub.Answer($"repos/{Repository}/compare/{OldCommit}...{ReleaseCommit}", HttpStatusCode.OK, """{"status":"ahead"}""");
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        DateTimeOffset foundAt = _time.GetUtcNow();

        await CreateService().GetAsync(OldCommit, cancellationToken);
        _gitHub.Answer($"repos/{Repository}/releases/latest", HttpStatusCode.ServiceUnavailable, "{}");
        _time.Advance(TimeSpan.FromMinutes(1));
        LatestVersion afterRestart = await CreateService().GetAsync(OldCommit, cancellationToken);

        Assert.Equal(ReleaseLookup.Found, afterRestart.Lookup);
        Assert.NotNull(afterRestart.Release);
        Assert.Equal(("v1.0", "First release", ReleaseCommit, "https://github.com/owner/suite/releases/tag/v1.0"), (afterRestart.Release.Tag, afterRestart.Release.Name, afterRestart.Release.Commit, afterRestart.Release.PageUrl));
        Assert.Equal(new DateTimeOffset(2026, 10, 21, 12, 0, 0, TimeSpan.Zero), afterRestart.Release.PublishedAt);
        Assert.Equal(foundAt, afterRestart.KeptReleaseFoundAt);
        Assert.Equal(BuildFreshness.Outdated, afterRestart.AskedBuild);
    }

    [Fact]
    public async Task TheKeptReleaseSaysWhenGitHubLastGaveIt()
    {
        AnswerRelease();
        LatestVersionService service = CreateService();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        await service.GetAsync(null, cancellationToken);
        _time.Advance(CheckInterval + TimeSpan.FromMinutes(1));
        DateTimeOffset foundAgainAt = _time.GetUtcNow();
        await service.GetAsync(null, cancellationToken);
        _gitHub.Answer($"repos/{Repository}/releases/latest", HttpStatusCode.ServiceUnavailable, "{}");
        _time.Advance(CheckInterval + TimeSpan.FromMinutes(1));
        LatestVersion kept = await service.GetAsync(null, cancellationToken);

        Assert.Equal(foundAgainAt, kept.KeptReleaseFoundAt);
    }

    [Fact]
    public async Task ANewerReleaseReplacesTheKeptOneWithItsOwnComparisons()
    {
        AnswerRelease();
        _gitHub.Answer($"repos/{Repository}/compare/{OldCommit}...{ReleaseCommit}", HttpStatusCode.OK, """{"status":"ahead"}""");
        LatestVersionService service = CreateService();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        await service.GetAsync(OldCommit, cancellationToken);
        AnswerRelease("v1.1", NewerCommit);
        _time.Advance(CheckInterval + TimeSpan.FromMinutes(1));
        await service.GetAsync(null, cancellationToken);
        _gitHub.Answer($"repos/{Repository}/releases/latest", HttpStatusCode.ServiceUnavailable, "{}");
        _time.Advance(CheckInterval + TimeSpan.FromMinutes(1));
        LatestVersion kept = await CreateService().GetAsync(OldCommit, cancellationToken);

        Assert.Equal(("v1.1", NewerCommit), (kept.Release?.Tag, kept.Release?.Commit));
        Assert.Equal(BuildFreshness.Unknown, kept.AskedBuild);
    }

    [Fact]
    public async Task TheKeptReleaseIsNotOfferedWithoutARepository()
    {
        AnswerRelease();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        await CreateService().GetAsync(null, cancellationToken);
        LatestVersion latest = await CreateService(repository: null).GetAsync(null, cancellationToken);

        Assert.Equal(ReleaseLookup.Unreachable, latest.Lookup);
        Assert.Null(latest.Release);
        Assert.Null(latest.KeptReleaseFoundAt);
    }

    // The repository was made private, or the release's tag was removed: GitHub answered, so it is not a failure that passes.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task TheKeptReleaseIsNoLongerKeptWhenGitHubNoLongerShowsTheRepositoryOrTheTag(bool tagIsMissing)
    {
        AnswerRelease();
        LatestVersionService service = CreateService();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        await service.GetAsync(null, cancellationToken);
        if (tagIsMissing)
        {
            _gitHub.Answer($"repos/{Repository}/commits/v1.0", HttpStatusCode.UnprocessableEntity, "{}");
        }
        else
        {
            _gitHub.Answer($"repos/{Repository}/releases/latest", HttpStatusCode.NotFound, "{}");
            _gitHub.Answer($"repos/{Repository}", HttpStatusCode.NotFound, "{}");
        }

        _time.Advance(CheckInterval + TimeSpan.FromMinutes(1));
        LatestVersion latest = await service.GetAsync(null, cancellationToken);
        _gitHub.Answer($"repos/{Repository}/releases/latest", HttpStatusCode.ServiceUnavailable, "{}");
        _time.Advance(CheckInterval + TimeSpan.FromMinutes(1));
        LatestVersion unreachable = await service.GetAsync(null, cancellationToken);
        LatestVersion afterRestart = await CreateService().GetAsync(null, cancellationToken);

        Assert.Equal(ReleaseLookup.Unreachable, latest.Lookup);
        Assert.Null(latest.Release);
        Assert.Equal(ReleaseLookup.Unreachable, unreachable.Lookup);
        Assert.Null(unreachable.Release);
        Assert.Equal(ReleaseLookup.Unreachable, afterRestart.Lookup);
        Assert.Null(afterRestart.Release);
    }

    // A release GitHub no longer has was withdrawn: it is not offered again, not even while GitHub cannot be reached later or after a restart.
    [Fact]
    public async Task AWithdrawnReleaseIsNoLongerKept()
    {
        AnswerRelease();
        LatestVersionService service = CreateService();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;

        await service.GetAsync(null, cancellationToken);
        _gitHub.Answer($"repos/{Repository}/releases/latest", HttpStatusCode.NotFound, "{}");
        _gitHub.Answer($"repos/{Repository}", HttpStatusCode.OK, "{}");
        _time.Advance(CheckInterval + TimeSpan.FromMinutes(1));
        LatestVersion withdrawn = await service.GetAsync(null, cancellationToken);
        _gitHub.Answer($"repos/{Repository}/releases/latest", HttpStatusCode.ServiceUnavailable, "{}");
        _time.Advance(CheckInterval + TimeSpan.FromMinutes(1));
        LatestVersion unreachable = await service.GetAsync(null, cancellationToken);
        LatestVersion afterRestart = await CreateService().GetAsync(null, cancellationToken);

        Assert.Equal(ReleaseLookup.NoRelease, withdrawn.Lookup);
        Assert.Equal(ReleaseLookup.Unreachable, unreachable.Lookup);
        Assert.Null(unreachable.Release);
        Assert.Equal(ReleaseLookup.Unreachable, afterRestart.Lookup);
        Assert.Null(afterRestart.Release);
    }

    public void Dispose() =>
        _directory.Dispose();

    private void AnswerRelease(string tag = "v1.0", string commit = ReleaseCommit)
    {
        _gitHub.Answer($"repos/{Repository}/releases/latest", HttpStatusCode.OK,
            $$"""{"tag_name":"{{tag}}","name":"First release","html_url":"https://github.com/owner/suite/releases/tag/{{tag}}","published_at":"2026-10-21T12:00:00Z"}""");
        _gitHub.Answer($"repos/{Repository}/commits/{tag}", HttpStatusCode.OK, $$"""{"sha":"{{commit}}"}""");
    }

    // Each service is a new start of the Api, with the same data directory.
    private LatestVersionService CreateService(string? repository = Repository) =>
        new LatestVersionService(
            new GitHubReleaseClient(new HttpClient(_gitHub)),
            new UpdateSettings(repository, CheckInterval, TimeSpan.FromMinutes(15)),
            _appBuild,
            _tooNewResources,
            new KeptReleaseStore(CreateStorageLocations()),
            _time,
            NullLogger<LatestVersionService>.Instance);

    private StorageLocations CreateStorageLocations() =>
        new StorageLocations(
            Path.Combine(_directory.Path, "catalog.db"),
            Path.Combine(_directory.Path, "ModLibrary"),
            Path.Combine(_directory.Path, "ships.db"),
            Path.Combine(_directory.Path, "characters.db"),
            Path.Combine(_directory.Path, "Updates"));

    private sealed class ManualTimeProvider : TimeProvider
    {
        private DateTimeOffset _now = new DateTimeOffset(2026, 10, 21, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() =>
            _now;

        public void Advance(TimeSpan time) =>
            _now += time;
    }
}
