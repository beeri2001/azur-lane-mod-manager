namespace AzurLaneModManager.Launcher.Tests;

public sealed class LauncherCommandLineParserTests
{
    private readonly LauncherCommandLineParser _parser = new LauncherCommandLineParser();

    [Fact]
    public void WithoutArgumentsTheLauncherOnlyStartsItsProgram()
    {
        LauncherCommandLine commandLine = _parser.Parse([]);

        Assert.False(commandLine.ApplyUpdate);
        Assert.Empty(commandLine.ProcessIdsToWaitFor);
        Assert.Empty(commandLine.PassedOnArguments);
    }

    [Fact]
    public void ArgumentsThatAreNotTheLaunchersArePassedOnInTheirOrder()
    {
        LauncherCommandLine commandLine = _parser.Parse(["--Api:Port=5199", "firewall", "--Storage:DataDirectory=data"]);

        Assert.False(commandLine.ApplyUpdate);
        Assert.Equal(["--Api:Port=5199", "firewall", "--Storage:DataDirectory=data"], commandLine.PassedOnArguments);
    }

    [Fact]
    public void AnUpdateWaitsForEachProcessItWasGiven()
    {
        LauncherCommandLine commandLine = _parser.Parse(["--apply-update", "--wait-for-process=1234", "--wait-for-process=5678"]);

        Assert.True(commandLine.ApplyUpdate);
        Assert.Equal([1234, 5678], commandLine.ProcessIdsToWaitFor);
        Assert.Empty(commandLine.PassedOnArguments);
    }

    [Fact]
    public void AStartCanWaitForAProcessWithoutApplyingAnUpdate()
    {
        LauncherCommandLine commandLine = _parser.Parse(["--wait-for-process=1234", "--Api:Port=5199"]);

        Assert.False(commandLine.ApplyUpdate);
        Assert.Equal([1234], commandLine.ProcessIdsToWaitFor);
        Assert.Equal(["--Api:Port=5199"], commandLine.PassedOnArguments);
    }

    [Theory]
    [InlineData("--wait-for-process=")]
    [InlineData("--wait-for-process=desktop")]
    [InlineData("--wait-for-process=-1")]
    public void AProcessIdThatIsNotANumberIsRefused(string argument) =>
        Assert.Throws<FormatException>(() => _parser.Parse([argument]));
}
