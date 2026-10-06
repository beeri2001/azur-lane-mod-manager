using AzurLaneModManager.Core.AzurLaneFiles;
using AzurLaneModManager.Core.Mods;

namespace AzurLaneModManager.Api.PrototypingApp.Importing;

/// <summary>
/// Where the files go whose game directory the planner does not know, and the category their mods get: the import
/// command's stand-in for the DesktopApp's review screen, where the user chooses these. For example loose loading screen
/// backgrounds, which the planner cannot tell apart from the gallery pictures of the same name.
/// </summary>
public sealed class GameDirectoryChoice
{
    private static readonly HashSet<string> KnownCategories =
    [
        ModConstants.Categories.Skin,
        ModConstants.Categories.LoadingScreen,
        ModConstants.Categories.LoginScreen
    ];

    /// <summary>
    /// A known game directory, in lower case.
    /// </summary>
    public string GameDirectory { get; }

    public string Category { get; }

    private GameDirectoryChoice(string gameDirectory, string category)
    {
        GameDirectory = gameDirectory;
        Category = category;
    }

    /// <summary>
    /// Creates a choice from what the user typed, checking both values.
    /// </summary>
    public static class Factory
    {
        /// <summary>
        /// The choice of this <paramref name="gameDirectory"/> and <paramref name="category"/>; null when either is not a
        /// known one.
        /// </summary>
        public static GameDirectoryChoice? Create(string gameDirectory, string category)
        {
            string? knownGameDirectory = KnownGameDirectories.FindExactMatch(gameDirectory);

            if (knownGameDirectory is null || !KnownCategories.Contains(category))
                return null;

            return new GameDirectoryChoice(knownGameDirectory, category);
        }
    }
}
