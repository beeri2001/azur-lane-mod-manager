using System.Reflection;
using AzurLaneModManager.AppStorage;
using Microsoft.Extensions.Configuration;

namespace AzurLaneModManager.DesktopApp.Data;

/// <summary>
/// Where the desktop app keeps its database, read from the "Storage" configuration section the way the Api reads its own
/// (<see cref="AppStorageSettings"/>). Every setting is optional: "DataDirectory" is the base (default:
/// %LocalAppData%\AzurLaneModManager\DesktopApp\Data, the directory MAUI's FileSystem.AppDataDirectory gives the app),
/// and the database file ("DatabasePath") defaults to a place inside it but can be moved anywhere. MAUI's own files (the
/// preferences, a cache) stay in MAUI's directory whatever the settings say.
/// </summary>
public sealed class StorageLocations
{
    private const string DatabasePathKey = "DatabasePath";
    private const string DatabaseFileName = "desktop-app.db";

    /// <summary>
    /// The SQLite file holding the desktop app's own data.
    /// </summary>
    public string DatabasePath { get; }

    public StorageLocations(string databasePath)
    {
        DatabasePath = databasePath;
    }

    /// <summary>
    /// Create the directory the database goes into, so it can be written.
    /// </summary>
    public void CreateDirectories() =>
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(DatabasePath))!);

    /// <summary>
    /// Reads the locations from the configuration.
    /// </summary>
    public static class Factory
    {
        /// <summary>
        /// The locations in <paramref name="configuration"/>, with the defaults of the app whose program is
        /// <paramref name="appAssembly"/> (its project's company and product).
        /// </summary>
        /// <exception cref="InvalidOperationException"><paramref name="appAssembly"/> names no company or no product.</exception>
        public static StorageLocations FromConfiguration(IConfiguration configuration, Assembly appAssembly)
        {
            AppStorageSettings settings = new AppStorageSettings(configuration, appAssembly);

            return new StorageLocations(settings.GetPath(DatabasePathKey, DatabaseFileName));
        }
    }
}
