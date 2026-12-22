using AzurLaneModManager.Api.Server;
using AzurLaneModManager.ApiContract.Updates;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Api.Tests.Server;

public sealed class StandaloneReleaseTests : IDisposable
{
    private const string StartedByScript = "1";

    private readonly TemporaryDirectory _directory = new TemporaryDirectory();

    private string ProgramDirectory => Path.Combine(_directory.Path, "Api");

    [Theory]
    [InlineData("linux-arm64", ReleaseFileKinds.ApiLinuxArm64)]
    [InlineData("linux-x64", ReleaseFileKinds.ApiLinuxX64)]
    public void AModServerTheScriptStartedUpdatesFromItsSystemsFile(string runtimeIdentifier, string expectedKind)
    {
        CreateRelease();

        StandaloneRelease? release = StandaloneRelease.Factory.Find(ProgramDirectory, StartedByScript, runtimeIdentifier);

        Assert.NotNull(release);
        Assert.Equal(Path.GetFullPath(_directory.Path), release.ReleaseDirectory);
        Assert.Equal(expectedKind, release.UpdateFileKind);
    }

    // Nothing would start it again after it ended for an update.
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void AModServerStartedWithoutTheScriptCannotUpdateItself(string? startedByScript)
    {
        CreateRelease();

        Assert.Null(StandaloneRelease.Factory.Find(ProgramDirectory, startedByScript, "linux-arm64"));
    }

    // A release has no file for these systems.
    [Theory]
    [InlineData("linux-arm")]
    [InlineData("linux-musl-x64")]
    [InlineData("win-x64")]
    public void AModServerOnASystemWithoutADownloadCannotUpdateItself(string runtimeIdentifier)
    {
        CreateRelease();

        Assert.Null(StandaloneRelease.Factory.Find(ProgramDirectory, StartedByScript, runtimeIdentifier));
    }

    [Fact]
    public void AModServerOutsideAReleaseCannotUpdateItself()
    {
        Directory.CreateDirectory(ProgramDirectory);

        Assert.Null(StandaloneRelease.Factory.Find(ProgramDirectory, StartedByScript, "linux-arm64"));
    }

    // Started directly, it hands over to its script, which can also finish an update that was cut off.
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void AModServerStartedWithoutTheScriptFindsItsScript(string? startedByScript)
    {
        CreateRelease();

        string? scriptPath = StandaloneRelease.Factory.FindSkippedStartScript(ProgramDirectory, startedByScript, "linux-arm64");

        Assert.Equal(Path.Combine(Path.GetFullPath(_directory.Path), "azurlanemodmanager-api.sh"), scriptPath);
    }

    // It would otherwise hand over to the script without end.
    [Fact]
    public void AModServerTheScriptStartedDoesNotHandOverToItAgain()
    {
        CreateRelease();

        Assert.Null(StandaloneRelease.Factory.FindSkippedStartScript(ProgramDirectory, StartedByScript, "linux-arm64"));
    }

    [Fact]
    public void AModServerOutsideAReleaseHasNoScriptToHandOverTo()
    {
        Directory.CreateDirectory(ProgramDirectory);

        Assert.Null(StandaloneRelease.Factory.FindSkippedStartScript(ProgramDirectory, startedByScript: null, "linux-arm64"));
    }

    [Fact]
    public void AModServerOnWindowsNeverHandsOverToTheScript()
    {
        CreateRelease();

        Assert.Null(StandaloneRelease.Factory.FindSkippedStartScript(ProgramDirectory, startedByScript: null, "win-x64"));
    }

    public void Dispose() =>
        _directory.Dispose();

    private void CreateRelease()
    {
        Directory.CreateDirectory(ProgramDirectory);
        File.WriteAllText(Path.Combine(_directory.Path, "azurlanemodmanager-api.sh"), "the start script");
    }
}
