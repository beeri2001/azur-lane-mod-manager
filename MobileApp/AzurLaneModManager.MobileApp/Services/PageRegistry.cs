using AzurLaneModManager.Mvvm;

namespace AzurLaneModManager.MobileApp.Services;

/// <summary>
/// Which page shows which view model, so a view model can ask for a page without knowing about pages.
/// </summary>
public sealed class PageRegistry
{
    private readonly Dictionary<Type, Type> _pageTypeByViewModelType = new();

    public void Add<TViewModel, TPage>() where TViewModel : ViewModelBase where TPage : Page
    {
        _pageTypeByViewModelType[typeof(TViewModel)] = typeof(TPage);
    }

    public Type GetPageType(Type viewModelType)
    {
        return _pageTypeByViewModelType.TryGetValue(viewModelType, out Type? pageType)
            ? pageType
            : throw new InvalidOperationException($"No page is registered for {viewModelType.Name}.");
    }
}
