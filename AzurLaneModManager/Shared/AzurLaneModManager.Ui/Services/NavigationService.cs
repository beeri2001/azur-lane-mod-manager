using AzurLaneModManager.Mvvm;

namespace AzurLaneModManager.Ui.Services;

public sealed class NavigationService : INavigationService
{
    private readonly IServiceProvider _services;
    private readonly PageRegistry _pageRegistry;

    public NavigationService(IServiceProvider services, PageRegistry pageRegistry)
    {
        _services = services;
        _pageRegistry = pageRegistry;
    }

    public Task PushAsync<TViewModel>() where TViewModel : ViewModelBase
    {
        return MainThread.InvokeOnMainThreadAsync(PushViewModelPageAsync);

        // Each page is one instance, so one already in the stack is not pushed again.
        Task PushViewModelPageAsync()
        {
            INavigation navigation = GetNavigation();
            Page page = GetPage<TViewModel>();

            return navigation.NavigationStack.Contains(page) ? Task.CompletedTask : navigation.PushAsync(page);
        }
    }

    public Task PushPageAsync<TPage>() where TPage : Page
    {
        return MainThread.InvokeOnMainThreadAsync(PushRegisteredPageAsync);

        Task PushRegisteredPageAsync() =>
            GetNavigation().PushAsync(_services.GetRequiredService<TPage>());
    }

    public Task PopAsync()
    {
        return MainThread.InvokeOnMainThreadAsync(PopPageAsync);

        Task PopPageAsync() =>
            GetNavigation().PopAsync();
    }

    public Task PushModalAsync<TViewModel>() where TViewModel : ViewModelBase
    {
        return MainThread.InvokeOnMainThreadAsync(PushModalPageAsync);

        Task PushModalPageAsync()
        {
            INavigation navigation = GetNavigation();
            Page page = GetPage<TViewModel>();

            return navigation.ModalStack.Contains(page) ? Task.CompletedTask : navigation.PushModalAsync(page);
        }
    }

    public Task CloseModalAsync<TViewModel>() where TViewModel : ViewModelBase
    {
        return MainThread.InvokeOnMainThreadAsync(CloseModalPageAsync);

        async Task CloseModalPageAsync()
        {
            INavigation navigation = GetNavigation();

            if (navigation.ModalStack.Contains(GetPage<TViewModel>()))
                await navigation.PopModalAsync();
        }
    }

    private Page GetPage<TViewModel>() where TViewModel : ViewModelBase =>
        (Page)_services.GetRequiredService(_pageRegistry.GetPageType(typeof(TViewModel)));

    // A window with a sidebar (the desktop app's flyout page) navigates in the section it shows, so the sidebar stays.
    private static INavigation GetNavigation()
    {
        Page page = Application.Current?.Windows.FirstOrDefault()?.Page
            ?? throw new InvalidOperationException("The app has no window with a page to navigate in yet.");

        return page is FlyoutPage flyoutPage ? flyoutPage.Detail.Navigation : page.Navigation;
    }
}
