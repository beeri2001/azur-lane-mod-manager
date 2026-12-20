using System.Globalization;
using AzurLaneModManager.Settings;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.DesktopApp.Windowing.Tests;

public sealed class SavedWindowPlacementTests
{
    private readonly InMemorySettingsStore _settingsStore = new InMemorySettingsStore();
    private readonly SavedWindowPlacement _savedPlacement;

    public SavedWindowPlacementTests()
    {
        _savedPlacement = new SavedWindowPlacement(_settingsStore);
    }

    [Fact]
    public void HasNoPlacementBeforeOneWasSaved() =>
        Assert.Null(_savedPlacement.Read());

    // A screen left of or above the main one has negative positions.
    [Theory]
    [InlineData(100, 50, 1, false)]
    [InlineData(-1920, -200, 1.25, true)]
    public void ReadsBackWhatWasSaved(int x, int y, double scaling, bool isMaximised)
    {
        WindowPlacement placement = new WindowPlacement(new ScreenRectangle(x, y, 1400, 900), scaling, isMaximised);

        _savedPlacement.Save(placement);

        Assert.Equal(placement, _savedPlacement.Read());
    }

    // The decimal comma of many languages would otherwise split the scaling in two.
    [Fact]
    public void ReadsBackWhatWasSavedInAnotherLanguage()
    {
        CultureInfo previousCulture = CultureInfo.CurrentCulture;
        CultureInfo culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        culture.NumberFormat.NegativeSign = "~";
        culture.NumberFormat.NumberDecimalSeparator = ",";
        WindowPlacement placement = new WindowPlacement(new ScreenRectangle(-300, 20, 1400, 900), scaling: 1.5, isMaximised: false);

        try
        {
            CultureInfo.CurrentCulture = culture;
            _savedPlacement.Save(placement);
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }

        Assert.Equal(placement, _savedPlacement.Read());
    }

    // A value changed by hand, or written by another version, must not keep the app from opening.
    [Theory]
    [InlineData("")]
    [InlineData("100,50,1400,900,1")]
    [InlineData("100,50,1400,900,1,False,1")]
    [InlineData("100,50,wide,900,1,False")]
    [InlineData("100,50,1400,900,1,maybe")]
    [InlineData("100,50,99999999999,900,1,False")]
    [InlineData("100,50,0,900,1,False")]
    [InlineData("100,50,1400,-900,1,False")]
    [InlineData("100,50,1400,900,large,False")]
    [InlineData("100,50,1400,900,0,False")]
    [InlineData("100,50,1400,900,NaN,False")]
    [InlineData("100,50,1400,900,Infinity,False")]
    public void IgnoresAValueThatIsNoPlacement(string value)
    {
        _settingsStore.Write(Setting.WindowPlacement, value);

        Assert.Null(_savedPlacement.Read());
    }
}
