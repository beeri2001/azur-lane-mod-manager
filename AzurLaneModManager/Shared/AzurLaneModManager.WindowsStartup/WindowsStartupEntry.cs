using Microsoft.Win32;

namespace AzurLaneModManager.WindowsStartup;

/// <summary>
/// An entry that starts a program when the current user signs in to Windows: a value under the user's "Run" registry
/// key, holding the program's quoted path.
/// </summary>
public sealed class WindowsStartupEntry
{
    /// <summary>
    /// The registry key, under the current user's, that Windows reads when the user signs in.
    /// </summary>
    public const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

    /// <summary>
    /// The name of the tray program's value under <see cref="RunKeyPath"/>.
    /// </summary>
    public const string TrayProgramValueName = "AzurLaneModManager.Api.Tray";

    private readonly string _keyPath;
    private readonly string _valueName;
    private readonly string _command;

    /// <param name="keyPath">The registry key under the current user's that holds the entry.</param>
    /// <param name="valueName">The entry's value name.</param>
    /// <param name="programPath">The full path of the program the entry starts.</param>
    public WindowsStartupEntry(string keyPath, string valueName, string programPath)
    {
        _keyPath = keyPath;
        _valueName = valueName;

        _command = $"\"{programPath}\"";
    }

    /// <summary>
    /// Whether the entry is there and starts this program. An entry that starts the program from another place (a copy
    /// that was moved) does not count, and registering replaces it.
    /// </summary>
    public bool IsRegistered()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(_keyPath);
        object? value = key?.GetValue(_valueName);

        return value is string command && string.Equals(command, _command, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Add the entry, or point an existing one at this program.
    /// </summary>
    /// <exception cref="UnauthorizedAccessException">The user may not change the key.</exception>
    /// <exception cref="System.Security.SecurityException">The user may not change the key.</exception>
    public void Register()
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(_keyPath);
        key.SetValue(_valueName, _command);
    }

    /// <summary>
    /// Remove the entry; nothing happens when it is not there.
    /// </summary>
    /// <exception cref="UnauthorizedAccessException">The user may not change the key.</exception>
    /// <exception cref="System.Security.SecurityException">The user may not change the key.</exception>
    public void Unregister()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(_keyPath, writable: true);
        key?.DeleteValue(_valueName, throwOnMissingValue: false);
    }
}
