namespace AzurLaneModManager.ApiContract.Mods;

/// <summary>
/// Where a mod's directory is, as the Api reports it: its path on the Api's machine, and that machine's name, so an app can tell whether the path is on its own
///  machine too.
/// </summary>
public class ModDirectoryInfo
{
    public string MachineName { get; set; } = string.Empty;

    public string Path { get; set; } = string.Empty;
}
