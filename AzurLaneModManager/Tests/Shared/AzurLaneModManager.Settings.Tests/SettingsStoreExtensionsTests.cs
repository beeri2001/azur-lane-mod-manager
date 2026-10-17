using AzurLaneModManager.Settings.Tests.Support;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.Settings.Tests;

public sealed class SettingsStoreExtensionsTests
{
    [Fact]
    public void ReadsBackAChoiceThatWasWritten()
    {
        InMemorySettingsStore settingsStore = new InMemorySettingsStore();

        settingsStore.WriteChoice(Setting.Theme, Flavour.Salty);

        Assert.Equal(Flavour.Salty, settingsStore.ReadChoice(Setting.Theme, Flavour.Plain));
    }

    [Fact]
    public void WritesAChoiceByItsName()
    {
        InMemorySettingsStore settingsStore = new InMemorySettingsStore();

        settingsStore.WriteChoice(Setting.Theme, Flavour.Sweet);

        Assert.Equal(nameof(Flavour.Sweet), settingsStore.Read(Setting.Theme));
    }

    [Fact]
    public void GivesTheFallbackWhenNothingIsSaved()
    {
        InMemorySettingsStore settingsStore = new InMemorySettingsStore();

        Assert.Equal(Flavour.Sweet, settingsStore.ReadChoice(Setting.Theme, Flavour.Sweet));
    }

    [Theory]
    [InlineData("Bitter")]
    [InlineData("")]
    [InlineData("99")]
    public void GivesTheFallbackWhenWhatIsSavedIsNoMember(string saved)
    {
        InMemorySettingsStore settingsStore = new InMemorySettingsStore();
        settingsStore.Write(Setting.Theme, saved);

        Assert.Equal(Flavour.Plain, settingsStore.ReadChoice(Setting.Theme, Flavour.Plain));
    }

    [Fact]
    public void KeepsEachSettingApart()
    {
        InMemorySettingsStore settingsStore = new InMemorySettingsStore();

        settingsStore.WriteChoice(Setting.Theme, Flavour.Salty);

        Assert.Equal(Flavour.Plain, settingsStore.ReadChoice(Setting.ModCardSize, Flavour.Plain));
        Assert.Null(settingsStore.Read(Setting.ApiAddress));
    }
}
