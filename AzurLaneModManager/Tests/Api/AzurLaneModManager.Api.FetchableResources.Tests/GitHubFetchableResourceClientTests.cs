using System.Net;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Api.FetchableResources.Tests;

public sealed class FetchableResourceClientTests
{
    private static readonly Uri BaseAddress = new Uri("https://example.test/fetchable-resources/");
    private static readonly Uri ShipsAddress = new Uri(BaseAddress, "ships.json");

    private readonly FakeResourceServer _server = new FakeResourceServer();
    private readonly FakeResource _resource = new FakeResource("ships.json");

    [Fact]
    public async Task HandsTheFileAtTheBaseAddressToItsResource()
    {
        _server.Serve(ShipsAddress, "version 1");

        FetchableResourceOutcome outcome = await CreateClient().FetchAsync(_resource, TestContext.Current.CancellationToken);

        Assert.Equal(FetchableResourceOutcome.Updated, outcome);
        Assert.Equal(ShipsAddress, Assert.Single(_server.RequestedAddresses));
        Assert.Equal("version 1", _resource.HeldContent);
    }

    [Fact]
    public async Task SaysWhenTheResourceHeldThisVersionAlready()
    {
        GitHubFetchableResourceClient client = CreateClient();
        CancellationToken cancellationToken = TestContext.Current.CancellationToken;
        _server.Serve(ShipsAddress, "version 1");
        await client.FetchAsync(_resource, cancellationToken);

        FetchableResourceOutcome outcome = await client.FetchAsync(_resource, cancellationToken);

        Assert.Equal(FetchableResourceOutcome.AlreadyCurrent, outcome);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task LeavesTheResourceAloneWhenTheAddressAnswersWithAnError(HttpStatusCode statusCode)
    {
        _server.Fail(ShipsAddress, statusCode);

        FetchableResourceOutcome outcome = await CreateClient().FetchAsync(_resource, TestContext.Current.CancellationToken);

        Assert.Equal(FetchableResourceOutcome.Unreachable, outcome);
        Assert.Equal(0, _resource.ApplyCount);
    }

    [Fact]
    public async Task LeavesTheResourceAloneWhenTheAddressCannotBeReached()
    {
        _server.BeUnreachable();

        FetchableResourceOutcome outcome = await CreateClient().FetchAsync(_resource, TestContext.Current.CancellationToken);

        Assert.Equal(FetchableResourceOutcome.Unreachable, outcome);
        Assert.Equal(0, _resource.ApplyCount);
    }

    [Fact]
    public async Task SaysWhenTheFileIsNotTheResource()
    {
        _server.Serve(ShipsAddress, FakeResource.InvalidContent);

        FetchableResourceOutcome outcome = await CreateClient().FetchAsync(_resource, TestContext.Current.CancellationToken);

        Assert.Equal(FetchableResourceOutcome.NotValid, outcome);
        Assert.Null(_resource.HeldContent);
    }

    [Fact]
    public async Task SaysWhenTheFileIsTooNewForItsResource()
    {
        _server.Serve(ShipsAddress, FakeResource.TooNewContent);

        FetchableResourceOutcome outcome = await CreateClient().FetchAsync(_resource, TestContext.Current.CancellationToken);

        Assert.Equal(FetchableResourceOutcome.TooNew, outcome);
        Assert.Null(_resource.HeldContent);
    }

    private GitHubFetchableResourceClient CreateClient() =>
        new GitHubFetchableResourceClient(new FakeHttpClientFactory(new HttpClient(_server)), new FetchableResourceSettings(BaseAddress, TimeSpan.FromHours(6)));
}
