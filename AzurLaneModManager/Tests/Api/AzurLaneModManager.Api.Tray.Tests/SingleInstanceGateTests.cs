namespace AzurLaneModManager.Api.Tray.Tests;

public sealed class SingleInstanceGateTests
{
    // A name of each test's own, so no test meets another's gate or the real tray program's.
    private static string CreateGateName() =>
        $@"Local\AzurLaneModManager.Tests.{Guid.NewGuid():N}";

    [Fact]
    public void TheFirstToEnterGetsThrough()
    {
        using SingleInstanceGate? gate = SingleInstanceGate.Factory.TryEnter(CreateGateName());

        Assert.NotNull(gate);
    }

    [Fact]
    public void ASecondEnterIsRefusedWhileTheFirstHoldsTheGate()
    {
        string name = CreateGateName();
        using SingleInstanceGate? first = SingleInstanceGate.Factory.TryEnter(name);

        using SingleInstanceGate? second = SingleInstanceGate.Factory.TryEnter(name);

        Assert.NotNull(first);
        Assert.Null(second);
    }

    [Fact]
    public void TheGateCanBeEnteredAgainOnceReleased()
    {
        string name = CreateGateName();
        SingleInstanceGate? first = SingleInstanceGate.Factory.TryEnter(name);
        Assert.NotNull(first);
        first.Dispose();

        using SingleInstanceGate? second = SingleInstanceGate.Factory.TryEnter(name);

        Assert.NotNull(second);
    }

    [Fact]
    public void GatesWithOtherNamesDoNotBlockEachOther()
    {
        using SingleInstanceGate? first = SingleInstanceGate.Factory.TryEnter(CreateGateName());
        using SingleInstanceGate? second = SingleInstanceGate.Factory.TryEnter(CreateGateName());

        Assert.NotNull(first);
        Assert.NotNull(second);
    }
}
