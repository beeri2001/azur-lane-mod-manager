using Microsoft.Extensions.Configuration;

namespace AzurLaneModManager.AppStorage.Tests;

// Only paths are worked out here; nothing is read or written.
public sealed class AppStorageSettingsTests
{
    private const string ElsewhereVariable = "AZLM_APP_STORAGE_TESTS_ELSEWHERE";

    private static readonly string LocalAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

    [Fact]
    public void WithoutSettingsTheDataIsInTheAppsCompanyAndProductDirectory()
    {
        AppStorageSettings settings = CreateSettings([]);

        Assert.Equal(Path.Combine(LocalAppData, "TestCompany", "TestProduct", "Data"), settings.DataDirectory);
        Assert.Equal(Path.Combine(LocalAppData, "TestCompany", "TestProduct", "Data", "catalog.db"), settings.GetPath("DatabasePath", "catalog.db"));
    }

    [Fact]
    public void ADataDirectorySettingMovesEverythingThatHasNoSettingOfItsOwn()
    {
        string dataDirectory = Path.Combine(Path.GetTempPath(), "Moved");

        AppStorageSettings settings = CreateSettings(new Dictionary<string, string?> { ["Storage:DataDirectory"] = dataDirectory });

        Assert.Equal(dataDirectory, settings.DataDirectory);
        Assert.Equal(Path.Combine(dataDirectory, "catalog.db"), settings.GetPath("DatabasePath", "catalog.db"));
    }

    [Fact]
    public void ASettingOfItsOwnMovesOnlyThatFileAndMayHoldEnvironmentVariables()
    {
        // A variable of the test's own, so it is there on every platform (%LocalAppData% is Windows' only).
        string elsewhere = Path.Combine(Path.GetTempPath(), "Elsewhere");
        Environment.SetEnvironmentVariable(ElsewhereVariable, elsewhere);

        AppStorageSettings settings = CreateSettings(new Dictionary<string, string?>
        {
            ["Storage:DatabasePath"] = " " + Path.Combine($"%{ElsewhereVariable}%", "catalog.db") + " "
        });

        Assert.Equal(Path.Combine(elsewhere, "catalog.db"), settings.GetPath("DatabasePath", "catalog.db"));
        Assert.Equal(Path.Combine(LocalAppData, "TestCompany", "TestProduct", "Data", "ModLibrary"), settings.GetPath("ModLibraryDirectory", "ModLibrary"));
    }

    // The program's directory, not the current directory: a program started by another one (the tray program by the desktop app, or by Windows) does not choose that.
    [Fact]
    public void ARelativeSettingIsReadFromTheProgramsDirectory()
    {
        string programDirectory = AppContext.BaseDirectory;

        AppStorageSettings settings = CreateSettings(new Dictionary<string, string?>
        {
            ["Storage:DataDirectory"] = Path.Combine("..", "ApiData"),
            ["Storage:DatabasePath"] = Path.Combine("Databases", "catalog.db")
        });

        Assert.Equal(Path.GetFullPath(Path.Combine(programDirectory, "..", "ApiData")), settings.DataDirectory);
        Assert.Equal(Path.GetFullPath(Path.Combine(programDirectory, "..", "ApiData", "ModLibrary")), settings.GetPath("ModLibraryDirectory", "ModLibrary"));
        Assert.Equal(Path.GetFullPath(Path.Combine(programDirectory, "Databases", "catalog.db")), settings.GetPath("DatabasePath", "catalog.db"));
    }

    [Fact]
    public void AnEmptySettingKeepsTheDefault()
    {
        AppStorageSettings settings = CreateSettings(new Dictionary<string, string?> { ["Storage:DataDirectory"] = " ", ["Storage:DatabasePath"] = "" });

        Assert.Equal(Path.Combine(LocalAppData, "TestCompany", "TestProduct", "Data", "catalog.db"), settings.GetPath("DatabasePath", "catalog.db"));
    }

    private static AppStorageSettings CreateSettings(Dictionary<string, string?> values)
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();

        return new AppStorageSettings(configuration, typeof(AppStorageSettingsTests).Assembly);
    }
}
