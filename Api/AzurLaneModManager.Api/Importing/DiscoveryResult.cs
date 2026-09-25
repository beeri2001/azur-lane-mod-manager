namespace AzurLaneModManager.Api.Importing;

public enum DiscoveryResultKind
{
    /// <summary>A mod that can be imported.</summary>
    Mod,

    /// <summary>A folder with nothing to import, which is not a mistake (for example an empty mod folder).</summary>
    Skipped,

    /// <summary>A folder that looks like a mod but is wrong (for example a misspelled game folder): it is not imported.</summary>
    Invalid
}

/// <summary>
/// What a format found in one folder: a mod, nothing to import, or a validation error.
/// </summary>
public sealed class DiscoveryResult
{
    public DiscoveryResultKind Kind { get; }

    public DiscoveredMod? Mod { get; }

    public string? Folder { get; }

    public string? Message { get; }

    private DiscoveryResult(DiscoveryResultKind kind, DiscoveredMod? mod, string? folder, string? message)
    {
        Kind = kind;
        Mod = mod;
        Folder = folder;
        Message = message;
    }

    public static DiscoveryResult ForMod(DiscoveredMod mod)
    {
        return new DiscoveryResult(DiscoveryResultKind.Mod, mod, null, null);
    }

    public static DiscoveryResult Skipped(string folder, string message)
    {
        return new DiscoveryResult(DiscoveryResultKind.Skipped, null, folder, message);
    }

    public static DiscoveryResult Invalid(string folder, string message)
    {
        return new DiscoveryResult(DiscoveryResultKind.Invalid, null, folder, message);
    }
}
