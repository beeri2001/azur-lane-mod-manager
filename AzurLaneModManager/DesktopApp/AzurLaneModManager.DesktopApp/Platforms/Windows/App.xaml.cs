using AzurLaneModManager.Mvvm;

namespace AzurLaneModManager.DesktopApp.WinUI;

/// <summary>
/// The Windows application that starts the MAUI app.
/// It writes every exception nothing handled to the error log (<see cref="IErrorReporter"/>) before the app ends, so a crash leaves its cause behind; it handles none
///  of them itself.
/// </summary>
public partial class App : MauiWinUIApplication
{
    // Null until the MAUI app is created; an exception before that is not logged.
    private IErrorReporter? _errorReporter;

    public App()
    {
        InitializeComponent();

        UnhandledException += ReportWindowException;
        AppDomain.CurrentDomain.UnhandledException += ReportAppException;
        TaskScheduler.UnobservedTaskException += ReportTaskException;
    }

    protected override MauiApp CreateMauiApp()
    {
        MauiApp mauiApp = MauiProgram.CreateMauiApp();
        _errorReporter = mauiApp.Services.GetRequiredService<IErrorReporter>();
        return mauiApp;
    }

    // WinUI's message can say more than the exception, which for an error from inside WinUI is often a bare COM error.
    private void ReportWindowException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e) =>
        _errorReporter?.Report(e.Exception, $"Something in the window that nothing handled (\"{e.Message}\")");

    private void ReportAppException(object sender, System.UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception exception)
            _errorReporter?.Report(exception, "Something in the app that nothing handled");
    }

    private void ReportTaskException(object? sender, UnobservedTaskExceptionEventArgs e) =>
        _errorReporter?.Report(e.Exception, "A task whose failure nothing looked at");
}
