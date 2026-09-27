using AzurLaneModManager.Mvvm;

namespace AzurLaneModManager.MobileApp.Services;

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
        return MainThread.InvokeOnMainThreadAsync(PushOnMainThreadAsync);

        Task PushOnMainThreadAsync() =>
            GetNavigation().PushAsync(GetPage<TViewModel>());
    }

    public Task PushPageAsync<TPage>() where TPage : Page
    {
        return MainThread.InvokeOnMainThreadAsync(PushOnMainThreadAsync);

        Task PushOnMainThreadAsync() =>
            GetNavigation().PushAsync(_services.GetRequiredService<TPage>());
    }

    public Task PopAsync()
    {
        return MainThread.InvokeOnMainThreadAsync(PopOnMainThreadAsync);

        Task PopOnMainThreadAsync() =>
            GetNavigation().PopAsync();
    }

    public Task PushModalAsync<TViewModel>() where TViewModel : ViewModelBase
    {
        return MainThread.InvokeOnMainThreadAsync(PushModalOnMainThreadAsync);

        Task PushModalOnMainThreadAsync()
        {
            INavigation navigation = GetNavigation();
            Page page = GetPage<TViewModel>();

            return navigation.ModalStack.Contains(page) ? Task.CompletedTask : navigation.PushModalAsync(page);
        }
    }

    public Task CloseModalAsync<TViewModel>() where TViewModel : ViewModelBase
    {
        return MainThread.InvokeOnMainThreadAsync(CloseModalOnMainThreadAsync);

        async Task CloseModalOnMainThreadAsync()
        {
            INavigation navigation = GetNavigation();

            if (navigation.ModalStack.Contains(GetPage<TViewModel>()))
                await navigation.PopModalAsync();
        }
    }

    private Page GetPage<TViewModel>() where TViewModel : ViewModelBase =>
        (Page)_services.GetRequiredService(_pageRegistry.GetPageType(typeof(TViewModel)));

    private static INavigation GetNavigation() =>
        Application.Current?.Windows.FirstOrDefault()?.Page?.Navigation
            ?? throw new InvalidOperationException("The app has no window with a page to navigate in yet.");
}
