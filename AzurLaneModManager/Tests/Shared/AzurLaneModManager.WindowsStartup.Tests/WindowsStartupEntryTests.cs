using Microsoft.Win32;

namespace AzurLaneModManager.WindowsStartup.Tests;

/// <summary>
/// The entry's tests write to a registry key of their own under the current user's, never to Windows' real "Run" key,
/// and delete it afterwards.
/// </summary>
public sealed class WindowsStartupEntryTests : IDisposable
{
    private const string TestsKeyPath = @"Software\AzurLaneModManager.Tests";
    private const string ValueName = "TrayProgram";
    private const string ProgramPath = @"C:\Programs\Azur Lane Mod Manager\Api\AzurLaneModManager.Api.Tray.exe";

    private readonly string _keyPath = $@"{TestsKeyPath}\{Guid.NewGuid():N}";

    [Fact]
    public void AnEntryThatIsNotThereIsNotRegistered()
    {
        WindowsStartupEntry entry = new WindowsStartupEntry(_keyPath, ValueName, ProgramPath);

        Assert.False(entry.IsRegistered());
    }

    [Fact]
    public void RegisteringWritesTheQuotedProgramPath()
    {
        WindowsStartupEntry entry = new WindowsStartupEntry(_keyPath, ValueName, ProgramPath);

        entry.Register();

        Assert.True(entry.IsRegistered());
        Assert.Equal($"\"{ProgramPath}\"", ReadValue());
    }

    [Fact]
    public void UnregisteringRemovesTheEntry()
    {
        WindowsStartupEntry entry = new WindowsStartupEntry(_keyPath, ValueName, ProgramPath);
        entry.Register();

        entry.Unregister();

        Assert.False(entry.IsRegistered());
        Assert.Null(ReadValue());
    }

    [Fact]
    public void UnregisteringAnEntryThatIsNotThereDoesNothing()
    {
        WindowsStartupEntry entry = new WindowsStartupEntry(_keyPath, ValueName, ProgramPath);

        entry.Unregister();

        Assert.False(entry.IsRegistered());
    }

    [Fact]
    public void AnEntryForTheProgramInAnotherPlaceIsNotRegistered()
    {
        WindowsStartupEntry movedCopy = new WindowsStartupEntry(_keyPath, ValueName, @"D:\Old place\AzurLaneModManager.Api.Tray.exe");
        movedCopy.Register();
        WindowsStartupEntry entry = new WindowsStartupEntry(_keyPath, ValueName, ProgramPath);

        Assert.False(entry.IsRegistered());
    }

    [Fact]
    public void RegisteringReplacesAnEntryForTheProgramInAnotherPlace()
    {
        WindowsStartupEntry movedCopy = new WindowsStartupEntry(_keyPath, ValueName, @"D:\Old place\AzurLaneModManager.Api.Tray.exe");
        movedCopy.Register();
        WindowsStartupEntry entry = new WindowsStartupEntry(_keyPath, ValueName, ProgramPath);

        entry.Register();

        Assert.True(entry.IsRegistered());
        Assert.Equal($"\"{ProgramPath}\"", ReadValue());
    }

    public void Dispose()
    {
        Registry.CurrentUser.DeleteSubKeyTree(_keyPath, throwOnMissingSubKey: false);

        // The tests' common key goes too once the last test is done with it.
        using RegistryKey? testsKey = Registry.CurrentUser.OpenSubKey(TestsKeyPath);
        bool isEmpty = testsKey is not null && testsKey.SubKeyCount == 0 && testsKey.ValueCount == 0;
        if (isEmpty)
            Registry.CurrentUser.DeleteSubKey(TestsKeyPath, throwOnMissingSubKey: false);
    }

    private string? ReadValue()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(_keyPath);

        return key?.GetValue(ValueName) as string;
    }
}
