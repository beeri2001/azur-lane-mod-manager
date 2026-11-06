using AzurLaneModManager.Mvvm;

namespace AzurLaneModManager.Ui.Services;

/// <summary>
/// Shows and closes pages for the view models, by view model, so a view model never touches a page.
/// Every method can be called from any thread.
/// </summary>
public interface INavigationService
{
    /// <summary>
    /// Show the page of <typeparamref name="TViewModel"/> on top of the current one, with a back button.
    /// Does nothing when it is in the stack already.
    /// </summary>
    Task PushAsync<TViewModel>() where TViewModel : ViewModelBase;

    /// <summary>
    /// Show a page that has no view model (the debug tools) on top of the current one, with a back button.
    /// </summary>
    Task PushPageAsync<TPage>() where TPage : Page;

    /// <summary>
    /// Go back from the page that was pushed last.
    /// </summary>
    Task PopAsync();

    /// <summary>
    /// Show the page of <typeparamref name="TViewModel"/> as a form over everything.
    /// Does nothing when it is showing already.
    /// </summary>
    Task PushModalAsync<TViewModel>() where TViewModel : ViewModelBase;

    /// <summary>
    /// Close the form of <typeparamref name="TViewModel"/>.
    /// Does nothing when it is not showing.
    /// </summary>
    Task CloseModalAsync<TViewModel>() where TViewModel : ViewModelBase;
}
