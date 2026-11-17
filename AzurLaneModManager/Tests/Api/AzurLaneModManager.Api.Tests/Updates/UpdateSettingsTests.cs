using AzurLaneModManager.Api.Updates;
using Microsoft.Extensions.Configuration;

namespace AzurLaneModManager.Api.Tests.Updates;

public sealed class UpdateSettingsTests
{
#if DEBUG
    private const bool IsDebugBuild = true;
#else
    private const bool IsDebugBuild = false;
#endif

    [Fact]
    public void AsksGitHubItselfByDefault()
    {
        UpdateSettings settings = UpdateSettings.Factory.FromConfiguration(BuildConfiguration());

        Assert.Null(settings.GitHubApiAddress);
    }

    // A release build is never pointed at another update source.
    [Fact]
    public void TakesAnotherGitHubAddressOnlyInADebugBuild()
    {
        UpdateSettings settings = UpdateSettings.Factory.FromConfiguration(BuildConfiguration(("Updates:GitHubApiAddress", "http://localhost:5000/fake-github")));

        Assert.Equal(IsDebugBuild ? new Uri("http://localhost:5000/fake-github/") : null, settings.GitHubApiAddress);
    }

    [Fact]
    public void DownloadsTheReleasesFilesUnlessTurnedOff()
    {
        UpdateSettings byDefault = UpdateSettings.Factory.FromConfiguration(BuildConfiguration());
        UpdateSettings turnedOff = UpdateSettings.Factory.FromConfiguration(BuildConfiguration(("Updates:DownloadReleaseFiles", "false")));

        Assert.True(byDefault.DownloadsReleaseFiles);
        Assert.False(turnedOff.DownloadsReleaseFiles);
    }

    [Theory]
    [InlineData("fake-github/")]
    [InlineData("file:///C:/fake-github/")]
    public void RefusesAGitHubAddressThatIsNotHttpOrHttps(string address)
    {
        Assert.SkipUnless(IsDebugBuild, "Only a debug build reads the address.");
        IConfiguration configuration = BuildConfiguration(("Updates:GitHubApiAddress", address));

        Exception? exception = Record.Exception(() => UpdateSettings.Factory.FromConfiguration(configuration));

        Assert.IsType<InvalidOperationException>(exception);
    }

    private static IConfiguration BuildConfiguration(params (string Key, string Value)[] settings)
    {
        IEnumerable<KeyValuePair<string, string?>> values =
            from setting in settings
            select new KeyValuePair<string, string?>(setting.Key, setting.Value);

        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }
}
