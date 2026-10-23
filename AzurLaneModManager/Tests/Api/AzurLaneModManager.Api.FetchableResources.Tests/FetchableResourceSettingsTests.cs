using Microsoft.Extensions.Configuration;

namespace AzurLaneModManager.Api.FetchableResources.Tests;

public sealed class FetchableResourceSettingsTests
{
    [Fact]
    public void FetchesFromTheSuitesFetchableResourcesTagEverySixHoursByDefault()
    {
        FetchableResourceSettings settings = FetchableResourceSettings.Factory.FromConfiguration(BuildConfiguration());

        Assert.Equal(new Uri("https://raw.githubusercontent.com/beeri2001/azur-lane-mod-manager/fetchable-resources/FetchableResources/"), settings.BaseAddress);
        Assert.Equal(TimeSpan.FromHours(6), settings.RefreshInterval);
    }

    [Fact]
    public void TakesTheAddressAndTheIntervalFromTheConfiguration()
    {
        FetchableResourceSettings settings = FetchableResourceSettings.Factory.FromConfiguration(BuildConfiguration(("FetchableResources:BaseAddress", "http://localhost/resources/"), ("FetchableResources:RefreshInterval", "00:30:00")));

        Assert.Equal(new Uri("http://localhost/resources/"), settings.BaseAddress);
        Assert.Equal(TimeSpan.FromMinutes(30), settings.RefreshInterval);
    }

    // Without the ending slash, the last part of the address would be replaced by a file's name instead of followed by it.
    [Fact]
    public void EndsTheAddressWithASlash()
    {
        FetchableResourceSettings settings = FetchableResourceSettings.Factory.FromConfiguration(BuildConfiguration(("FetchableResources:BaseAddress", "http://localhost/resources")));

        Assert.Equal(new Uri("http://localhost/resources/"), settings.BaseAddress);
    }

    [Theory]
    [InlineData("FetchableResources:BaseAddress", "resources/")]
    [InlineData("FetchableResources:BaseAddress", "file:///C:/resources/")]
    [InlineData("FetchableResources:RefreshInterval", "00:00:00")]
    public void RefusesASettingThatCannotBeUsed(string key, string value)
    {
        IConfiguration configuration = BuildConfiguration((key, value));

        Exception? exception = Record.Exception(() => FetchableResourceSettings.Factory.FromConfiguration(configuration));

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
