using AzurLaneModManager.Mods.Files;

namespace AzurLaneModManager.Mods.Directories;

/// <summary>
/// The fixed names inside a mod's directory (see <see cref="ModDirectoryLayout"/>).
/// </summary>
public static class ModDirectoryNames
{
    /// <summary>
    /// The name of the preview image inside a mod's directory, without an extension.
    /// </summary>
    public const string PreviewFileName = "preview";

    /// <summary>
    /// The name of the card image (see <see cref="Mod.HasCardImage"/>) inside a mod's directory, without an extension.
    /// </summary>
    public const string CardImageFileName = "card";

    /// <summary>
    /// The directory inside a mod's directory where the Api keeps the files of an edit until it is committed.
    /// No game file can have this name as its first directory.
    /// </summary>
    public const string EditDirectoryName = ".edit";

    /// <summary>
    /// The directory inside a mod's directory that holds its unused files (see <see cref="ModUnusedFile"/>), each at its path inside it; the same in the library and in
    ///  an exported mod.
    /// No game file can have this name as its first directory.
    /// </summary>
    public const string UnusedDirectoryName = "unused";
}
