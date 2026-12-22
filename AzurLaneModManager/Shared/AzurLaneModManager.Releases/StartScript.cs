namespace AzurLaneModManager.Releases;

/// <summary>
/// What the start script of a Linux release (Scripts/azurlanemodmanager-api.sh) and the mod server it starts agree on.
/// Both stay the same in every version, since after a swap that was undone the new version's script starts the old version's mod server.
/// </summary>
public static class StartScript
{
    /// <summary>
    /// The environment variable the script sets for the mod server it starts.
    /// Only that one can end for an update: nothing would start another one again.
    /// </summary>
    public const string StartedByScriptVariable = "AZURLANEMODMANAGER_STARTED_BY_SCRIPT";

    /// <summary>
    /// The exit code that asks the script to swap in the version unpacked in the update directory and start it; any other one ends the script too.
    /// </summary>
    public const int UpdateRequestedExitCode = 75;
}
