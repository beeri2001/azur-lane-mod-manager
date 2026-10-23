using AzurLaneModManager.Api.Ships;
using Microsoft.Extensions.Configuration;

namespace AzurLaneModManager.Api.Tests.Ships;

public sealed class ShipDataSettingsTests
{
    [Fact]
    public void FetchesFromTheSuitesFetchableResourcesTagEverySixHoursByDefault()
    {
        ShipDataSettings settings = ShipDataSettings.Factory.FromConfiguration(BuildConfiguration());

        Assert.Equal(new Uri("https://raw.githubusercontent.com/beeri2001/azur-lane-mod-manager/fetchable-resources/FetchableResources/ships.json"), settings.Address);
        Assert.Equal(TimeSpan.FromHours(6), settings.RefreshInterval);
    }

    [Fact]
    public void TakesTheAddressAndTheIntervalFromTheConfiguration()
    {
        ShipDataSettings settings = ShipDataSettings.Factory.FromConfiguration(BuildConfiguration(("ShipData:Address", "http://localhost/ships.json"), ("ShipData:RefreshInterval", "00:30:00")));

        Assert.Equal(new Uri("http://localhost/ships.json"), settings.Address);
        Assert.Equal(TimeSpan.FromMinutes(30), settings.RefreshInterval);
    }

    [Theory]
    [InlineData("ShipData:Address", "ships.json")]
    [InlineData("ShipData:Address", "file:///C:/ships.json")]
    [InlineData("ShipData:RefreshInterval", "00:00:00")]
    public void RefusesASettingThatCannotBeUsed(string key, string value)
    {
        IConfiguration configuration = BuildConfiguration((key, value));

        Exception? exception = Record.Exception(() => ShipDataSettings.Factory.FromConfiguration(configuration));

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
