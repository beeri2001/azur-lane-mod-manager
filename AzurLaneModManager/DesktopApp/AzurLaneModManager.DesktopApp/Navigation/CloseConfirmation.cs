using AzurLaneModManager.DesktopApp.ModUpload;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Services;
using Microsoft.UI.Windowing;

namespace AzurLaneModManager.DesktopApp.Navigation;

/// <summary>
/// Asks before the user closes the window while something would be lost with it: unsaved changes in a page of any section, an open import review, or the mods of an import that still runs.
/// </summary>
public sealed class CloseConfirmation
{
    private readonly SectionNavigator _sectionNavigator;
    private readonly ModUploadService _modUploadService;
    private readonly IDialogService _dialogService;
    private readonly IErrorReporter _errorReporter;
    private bool _isAsking;

    public CloseConfirmation(SectionNavigator sectionNavigator, ModUploadService modUploadService, IDialogService dialogService, IErrorReporter errorReporter)
    {
        _sectionNavigator = sectionNavigator;
        _modUploadService = modUploadService;
        _dialogService = dialogService;
        _errorReporter = errorReporter;
    }

    /// <summary>
    /// Ask before <paramref name="window"/> closes, from the moment Windows has created it.
    /// </summary>
    public void Attach(Window window)
    {
        window.HandlerChanged += OnHandlerChanged;

        void OnHandlerChanged(object? sender, EventArgs eventArgs)
        {
            if (window.Handler?.PlatformView is Microsoft.UI.Xaml.Window nativeWindow)
                nativeWindow.AppWindow.Closing += (_, closing) => OnClosing(nativeWindow, closing);
        }
    }

    // The window is kept open while the user is asked.
    // Closing it from code afterwards does not raise this again.
    private void OnClosing(Microsoft.UI.Xaml.Window nativeWindow, AppWindowClosingEventArgs closing)
    {
        List<string> losses = [.. _sectionNavigator.GetUnsavedChanges()];
        if (_modUploadService.IsUploading)
            losses.Add(DisplayableText.Close.ImportStillRunning);

        if (losses.Count == 0)
            return;

        closing.Cancel = true;
        if (_isAsking)
            return;

        _isAsking = true;
        Task.Run(AskAndCloseAsync);

        async Task AskAndCloseAsync()
        {
            try
            {
                await MainThread.InvokeOnMainThreadAsync(() => AskAsync(nativeWindow, losses));
            }
            catch (Exception exception)
            {
                _errorReporter.Report(exception, "Asking before the window closes");
            }
        }
    }

    private async Task AskAsync(Microsoft.UI.Xaml.Window nativeWindow, IReadOnlyList<string> losses)
    {
        try
        {
            if (await _dialogService.ConfirmAsync(DisplayableText.Close.Title, string.Join('\n', losses), DisplayableText.Close.Accept, DisplayableText.Common.Cancel))
                nativeWindow.Close();
        }
        finally
        {
            _isAsking = false;
        }
    }
}
