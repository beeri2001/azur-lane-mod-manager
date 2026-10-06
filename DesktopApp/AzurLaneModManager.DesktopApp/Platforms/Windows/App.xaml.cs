namespace AzurLaneModManager.DesktopApp.WinUI;

/// <summary>
/// The Windows application that starts the MAUI app.
/// </summary>
public partial class App : MauiWinUIApplication
{
    public App()
    {
        InitializeComponent();
    }

    protected override MauiApp CreateMauiApp() =>
        MauiProgram.CreateMauiApp();
}
