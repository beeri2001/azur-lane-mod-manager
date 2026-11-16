using System.Reflection;
using Microsoft.Extensions.Configuration;

namespace AzurLaneModManager.AppStorage;

/// <summary>
/// Where an app keeps its own data, read from the "Storage" configuration section.
/// "DataDirectory" is the base, by default %LocalAppData%\Company\Product\Data from the Company and the Product the app's project sets (for the desktop app the
///  directory MAUI's FileSystem.AppDataDirectory gives it too).
/// Each file or directory the app keeps there has a setting of its own (<see cref="GetPath"/>), so it can be moved anywhere.
/// A setting may hold environment variables (%LocalAppData%), and a relative path in a setting is read from the program's directory (as a release has it, the mod
///  server's data directory is "..\ApiData", next to the directory of its program).
/// </summary>
public sealed class AppStorageSettings
{
    private const string SectionName = "Storage";
    private const string DataDirectoryKey = "DataDirectory";
    private const string DataDirectoryName = "Data";

    private readonly IConfigurationSection _section;

    /// <summary>
    /// The directory the app's files and directories go into unless a setting of their own moves them.
    /// </summary>
    public string DataDirectory { get; }

    /// <summary>
    /// The settings in <paramref name="configuration"/> of the app whose program is <paramref name="appAssembly"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException"><paramref name="appAssembly"/> names no company or no product.</exception>
    public AppStorageSettings(IConfiguration configuration, Assembly appAssembly)
    {
        _section = configuration.GetSection(SectionName);

        DataDirectory = ValueOrDefault(_section[DataDirectoryKey], FindDefaultDataDirectory(appAssembly));
    }

    /// <summary>
    /// Where the setting <paramref name="key"/> puts a file or directory; without it, <paramref name="defaultName"/> in the <see cref="DataDirectory"/>.
    /// </summary>
    public string GetPath(string key, string defaultName) =>
        ValueOrDefault(_section[key], Path.Combine(DataDirectory, defaultName));

    private static string FindDefaultDataDirectory(Assembly appAssembly)
    {
        string company = appAssembly.GetCustomAttribute<AssemblyCompanyAttribute>()?.Company
            ?? throw new InvalidOperationException($"{appAssembly.GetName().Name} names no company.");
        string product = appAssembly.GetCustomAttribute<AssemblyProductAttribute>()?.Product
            ?? throw new InvalidOperationException($"{appAssembly.GetName().Name} names no product.");

        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), company, product, DataDirectoryName);
    }

    // From the program's directory, not the current directory: a program started by another one (the tray program by the desktop app, or by Windows) does not choose that.
    private static string ValueOrDefault(string? value, string defaultValue) =>
        string.IsNullOrWhiteSpace(value) ? defaultValue : Path.GetFullPath(Environment.ExpandEnvironmentVariables(value.Trim()), AppContext.BaseDirectory);
}
