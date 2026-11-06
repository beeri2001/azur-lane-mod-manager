namespace AzurLaneModManager.MobileApp.ModInstall.Tests.Support;

/// <summary>
/// Says whether Azur Lane is installed as the test sets it; installed unless told otherwise.
/// Never starts anything.
/// </summary>
internal sealed class FakeGameLauncher : IGameLauncher
{
    public bool IsInstalled { get; set; } = true;

    public void Launch()
    {
    }
}
