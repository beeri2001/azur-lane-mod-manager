using System.Net;
using System.Text;
using AzurLaneModManager.Api.FetchableResources;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.Api.Updates;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiContract.Requests.Versions;
using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;

namespace AzurLaneModManager.Api.Tests.Updates;

public sealed class LatestVersionTests
{
    private const string Repository = "owner/suite";
    private const string ReleaseCommit = "1111111111111111111111111111111111111111";
    private const string OldCommit = "2222222222222222222222222222222222222222";
    private static readonly TimeSpan CheckInterval = TimeSpan.FromHours(6);

    private readonly AppBuild _appBuild = new AppBuild();
    private readonly FakeGitHub _gitHub = new FakeGitHub();
    private readonly ManualTimeProvider _time = new ManualTimeProvider();
    private readonly TooNewResourceService _tooNewResources = new TooNewResourceService();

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

    private void AnswerRelease()
    {
        _gitHub.Answer($"repos/{Repository}/releases/latest", HttpStatusCode.OK,
            """{"tag_name":"v1.0","name":"First release","html_url":"https://github.com/owner/suite/releases/tag/v1.0","published_at":"2026-10-21T12:00:00Z"}""");
        _gitHub.Answer($"repos/{Repository}/commits/v1.0", HttpStatusCode.OK, $$"""{"sha":"{{ReleaseCommit}}"}""");
    }

    private LatestVersionService CreateService() =>
        new LatestVersionService(
            new GitHubReleaseClient(new HttpClient(_gitHub)),
            new UpdateSettings(Repository, CheckInterval, TimeSpan.FromMinutes(15)),
            _appBuild,
            _tooNewResources,
            _time,
            NullLogger<LatestVersionService>.Instance);

    // Answers set paths of GitHub's API with set answers; any other path is not found.
    private sealed class FakeGitHub : HttpMessageHandler
    {
        private readonly Lock _lock = new Lock();
        private readonly Dictionary<string, (HttpStatusCode Status, string Body)> _answers = [];
        private readonly List<string> _requestedPaths = [];

        public int RequestCount
        {
            get
            {
                lock (_lock)
                    return _requestedPaths.Count;
            }
        }

        public IReadOnlyList<string> RequestedPaths
        {
            get
            {
                lock (_lock)
                    return _requestedPaths.ToList();
            }
        }

        public void Answer(string path, HttpStatusCode status, string body)
        {
            lock (_lock)
                _answers[path] = (status, body);
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string path = Uri.UnescapeDataString(request.RequestUri!.AbsolutePath.TrimStart('/'));
            (HttpStatusCode Status, string Body) answer;
            lock (_lock)
            {
                _requestedPaths.Add(path);
                answer = _answers.GetValueOrDefault(path, (HttpStatusCode.NotFound, "{}"));
            }

            HttpResponseMessage response = new HttpResponseMessage(answer.Status)
            {
                Content = new StringContent(answer.Body, Encoding.UTF8, "application/json"),
                RequestMessage = request
            };

            return Task.FromResult(response);
        }
    }

    private sealed class ManualTimeProvider : TimeProvider
    {
        private DateTimeOffset _now = new DateTimeOffset(2026, 10, 21, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() =>
            _now;

        public void Advance(TimeSpan time) =>
            _now += time;
    }
}
