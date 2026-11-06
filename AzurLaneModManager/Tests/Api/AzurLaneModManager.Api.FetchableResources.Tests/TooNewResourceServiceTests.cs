namespace AzurLaneModManager.Api.FetchableResources.Tests;

public sealed class TooNewResourceServiceTests
{
    private readonly TooNewResourceService _service = new TooNewResourceService();

    [Fact]
    public void HoldsNoneBeforeAnyFetch() =>
        Assert.Empty(_service.FileNames);

    [Fact]
    public void HoldsTheResourcesThatWereTooNewInNameOrder()
    {
        _service.Record("ships.json", FetchableResourceOutcome.TooNew);
        _service.Record("other.json", FetchableResourceOutcome.Updated);
        _service.Record("alpha.json", FetchableResourceOutcome.TooNew);

        Assert.Equal(new[] { "alpha.json", "ships.json" }, _service.FileNames);
    }

    [Theory]
    [InlineData(FetchableResourceOutcome.Updated)]
    [InlineData(FetchableResourceOutcome.AlreadyCurrent)]
    public void AResourceThatWasTakenInIsNoLongerTooNew(FetchableResourceOutcome outcome)
    {
        _service.Record("ships.json", FetchableResourceOutcome.TooNew);

        _service.Record("ships.json", outcome);

        Assert.Empty(_service.FileNames);
    }

    // Such a fetch says nothing about whether the newest file can be read.
    [Theory]
    [InlineData(FetchableResourceOutcome.Unreachable)]
    [InlineData(FetchableResourceOutcome.NotValid)]
    public void AFetchThatDidNotReadTheFileKeepsWhatWasKnown(FetchableResourceOutcome outcome)
    {
        _service.Record("ships.json", FetchableResourceOutcome.TooNew);

        _service.Record("ships.json", outcome);

        Assert.Equal(new[] { "ships.json" }, _service.FileNames);
    }
}
