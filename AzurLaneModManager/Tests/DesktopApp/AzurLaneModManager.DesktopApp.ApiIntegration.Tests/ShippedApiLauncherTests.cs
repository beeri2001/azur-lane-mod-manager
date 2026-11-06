using AzurLaneModManager.DesktopApp.ApiIntegration.Launching;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Tests;

public sealed class ShippedApiLauncherTests
{
    [Fact]
    public void DoesNotStartAnythingWhenTheApiIsNotNextToTheApp()
    {
        using TemporaryDirectory appDirectory = new TemporaryDirectory();
        ShippedApiLauncher launcher = new ShippedApiLauncher(appDirectory.Path);

        Assert.False(launcher.TryStart());
    }
}
