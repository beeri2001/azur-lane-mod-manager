namespace AzurLaneModManager.Bundles.Identity;

/// <summary>
/// What a Unity bundle says about itself, in its AssetBundle object: which game file it is and what it needs. A mod created
/// from a game file keeps these of the original.
/// </summary>
public sealed class UnityBundleIdentity
{
    /// <summary>
    /// The bundle's name, which is its path in the game's bundles ("painting/duyisibao"), without the "AssetBundles/" root.
    /// </summary>
    public string GamePath { get; }

    /// <summary>
    /// The name of the Unity file inside the bundle ("CAB-447cfe3212a74b417b29b40e01fe61e2"), by which other bundles name
    /// this one as a dependency.
    /// </summary>
    public string CabName { get; }

    /// <summary>
    /// The Unity version that built the bundle ("2022.3.51f1").
    /// </summary>
    public string EngineVersion { get; }

    /// <summary>
    /// The CAB names of the bundles this one loads with it, as the bundle stores them (in lower case: compare them with
    /// <see cref="CabName"/> without regard to case).
    /// </summary>
    public IReadOnlyList<string> Dependencies { get; }

    /// <summary>
    /// The paths of the assets the bundle holds, in the game's project ("assets/prefab/painting/duyisibao.prefab"), each
    /// once.
    /// </summary>
    public IReadOnlyList<string> AssetPaths { get; }

    public UnityBundleIdentity(string gamePath, string cabName, string engineVersion, IReadOnlyList<string> dependencies, IReadOnlyList<string> assetPaths)
    {
        GamePath = gamePath;
        CabName = cabName;
        EngineVersion = engineVersion;
        Dependencies = dependencies;
        AssetPaths = assetPaths;
    }
}
