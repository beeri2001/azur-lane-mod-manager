namespace AzurLaneModManager.DesktopApp.Windowing.Tests;

public sealed class WindowPlacementFitterTests
{
    // The main screen with the taskbar at the bottom, and a second screen to its right.
    private static readonly Screen MainScreen = new Screen(new ScreenRectangle(0, 0, 1920, 1040), scaling: 1);
    private static readonly Screen RightScreen = new Screen(new ScreenRectangle(1920, 0, 1920, 1080), scaling: 1);

    // A large screen at a scaling of 200%.
    private static readonly Screen ScaledScreen = new Screen(new ScreenRectangle(0, 0, 3840, 2080), scaling: 2);

    private readonly WindowPlacementFitter _fitter = new WindowPlacementFitter();

    [Fact]
    public void KeepsAWindowThatLiesOnAScreen()
    {
        WindowPlacement window = CreatePlacement(200, 100, 1280, 800);

        Assert.Equal(window, _fitter.Fit(window, [MainScreen]));
    }

    [Fact]
    public void KeepsAWindowOnTheSecondScreen()
    {
        WindowPlacement window = CreatePlacement(2100, 100, 1280, 800);

        Assert.Equal(window, _fitter.Fit(window, [MainScreen, RightScreen]));
    }

    [Fact]
    public void KeepsAWindowThatLiesAcrossTwoScreens()
    {
        WindowPlacement window = CreatePlacement(1300, 100, 1280, 800);

        Assert.Equal(window, _fitter.Fit(window, [MainScreen, RightScreen]));
    }

    // Windows 10 and 11 give a window an invisible edge of some pixels: one that fills the left half of the screen starts left of it.
    [Fact]
    public void KeepsAWindowOfWhichOnlyTheInvisibleEdgesAreOffTheScreen()
    {
        WindowPlacement window = CreatePlacement(-7, 0, 1110, 1047);

        Assert.Equal(window, _fitter.Fit(window, [MainScreen]));
    }

    [Fact]
    public void MovesAWindowFromADisconnectedScreenToTheMainScreen()
    {
        WindowPlacement window = CreatePlacement(2100, 100, 1280, 800);

        Assert.Equal(CreatePlacement(640, 100, 1280, 800), _fitter.Fit(window, [MainScreen]));
    }

    [Fact]
    public void MovesAWindowPartlyOffTheScreensToTheScreenThatShowsMostOfIt()
    {
        WindowPlacement window = CreatePlacement(3000, 500, 1280, 800);

        Assert.Equal(CreatePlacement(2560, 280, 1280, 800), _fitter.Fit(window, [MainScreen, RightScreen]));
    }

    [Fact]
    public void MovesAWindowAboveTheScreenDown()
    {
        WindowPlacement window = CreatePlacement(-400, -300, 1280, 800);

        Assert.Equal(CreatePlacement(0, 0, 1280, 800), _fitter.Fit(window, [MainScreen]));
    }

    // The screen's resolution was lowered, or the window was on a larger screen that is gone.
    [Fact]
    public void ShrinksAWindowLargerThanTheScreen()
    {
        WindowPlacement window = CreatePlacement(100, 100, 2400, 1300);

        Assert.Equal(CreatePlacement(0, 0, 1920, 1040), _fitter.Fit(window, [MainScreen]));
    }

    // The same size to the user: twice the pixels at twice the scaling.
    [Fact]
    public void ScalesAWindowThatMovesToAScreenWithAnotherScaling()
    {
        WindowPlacement window = CreatePlacement(4000, 100, 1280, 800);

        Assert.Equal(CreatePlacement(1280, 100, 2560, 1600, scaling: 2), _fitter.Fit(window, [ScaledScreen]));
    }

    [Fact]
    public void ScalesAWindowInPlaceWhenItsScreenHasAnotherScalingNow()
    {
        WindowPlacement window = CreatePlacement(100, 50, 1800, 1200, scaling: 1.5);

        Assert.Equal(CreatePlacement(100, 50, 1200, 800), _fitter.Fit(window, [MainScreen]));
    }

    [Fact]
    public void KeepsAWindowMaximised()
    {
        WindowPlacement window = CreatePlacement(2100, 100, 1280, 800, isMaximised: true);

        Assert.Equal(CreatePlacement(640, 100, 1280, 800, isMaximised: true), _fitter.Fit(window, [MainScreen]));
    }

    [Fact]
    public void LeavesTheWindowAsItIsWhenNoScreenIsKnown()
    {
        WindowPlacement window = CreatePlacement(200, 100, 1280, 800);

        Assert.Equal(window, _fitter.Fit(window, []));
    }

    [Fact]
    public void MaximisingAWindowKeepsTheSizeAndPositionItReturnsTo()
    {
        WindowPlacement window = CreatePlacement(200, 100, 1280, 800);

        Assert.Equal(CreatePlacement(200, 100, 1280, 800, isMaximised: true), _fitter.Maximise(window, MainScreen, [MainScreen, RightScreen]));
    }

    // Windows + Shift + an arrow key moves a maximised window to another screen, where it must open again.
    [Fact]
    public void MovesAWindowMaximisedOnAnotherScreenToTheSamePlaceThere()
    {
        WindowPlacement window = CreatePlacement(200, 100, 1280, 800, isMaximised: true);

        Assert.Equal(CreatePlacement(2120, 100, 1280, 800, isMaximised: true), _fitter.Maximise(window, RightScreen, [MainScreen, RightScreen]));
    }

    private static WindowPlacement CreatePlacement(int x, int y, int width, int height, double scaling = 1, bool isMaximised = false) =>
        new WindowPlacement(new ScreenRectangle(x, y, width, height), scaling, isMaximised);
}
