using AzurLaneModManager.Progress.Ui.Views;
using Microsoft.Maui.Platform;
using AzurLaneModManager.MobileApp.Pages;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.MobileApp;

public class App : Application
{
    // The navigation bar's height while the screen is wider than tall.
    // Android has no smaller one of its own to ask for.
    private const int LandscapeNavigationBarHeight = 40;

    private readonly IServiceProvider _services;
    private readonly ThemeService _themeService;
    private NavigationPage? _navigationPage;
    private Window? _window;

    public App(IServiceProvider services, ThemeService themeService)
    {
        _services = services;
        _themeService = themeService;

        Resources.MergedDictionaries.Add(new Styles());
        Resources.MergedDictionaries.Add(new ProgressWindowResources());
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        // The theme the user chose last time, before anything is shown.
        _themeService.Apply();

        // Created only now, after the styles were added: a page created before them gets its page template afterwards, around content that then no longer receives the
        //  page's view model.
        MainPage mainPage = _services.GetRequiredService<MainPage>();

        _navigationPage = new NavigationPage(mainPage) { BarTextColor = AppColors.NavigationBarText };
        _navigationPage.SizeChanged += OnNavigationPageSizeChanged;

        // The navigation bar is dark in both themes and its colour reaches under the status bar, so the clock and the icons there are light.
        // A modal page has a window of its own and decides for itself (see ModDetailsPage).
        _window = new Window(_navigationPage) { StatusBarTheme = StatusBarTheme.Dark };

        return _window;
    }

    // In landscape mode a phone's display has little height, so the navigation bar is less tall there; in portrait it has the height the platform gives it.
    // The height is set on Android's own bar: MAUI's setting for it (the Android-specific NavigationPage.BarHeight) is only read when the bar is built, so it does not
    //  follow the phone being turned while the app is open.
    private void OnNavigationPageSizeChanged(object? sender, EventArgs eventArgs)
    {
        if (_navigationPage is null || _navigationPage.Width <= 0 || _navigationPage.Height <= 0)
            return;

        if (_window is not IToolbarElement toolbarElement || toolbarElement.Toolbar is null)
            return;

        // A page can hide the navigation bar; giving a hidden bar a height would show it again.
        IToolbar toolbar = toolbarElement.Toolbar;
        if (!toolbar.IsVisible)
            return;

        if (toolbar.Handler?.PlatformView is not Android.Views.View navigationBar)
            return;

        Android.Content.Context? context = navigationBar.Context;
        Android.Views.ViewGroup.LayoutParams? layout = navigationBar.LayoutParameters;
        if (context is null || layout is null)
            return;

        bool isLandscape = _navigationPage.Width > _navigationPage.Height;
        int height = isLandscape ? (int)context.ToPixels(LandscapeNavigationBarHeight) : GetPlatformNavigationBarHeight(context);
        if (layout.Height == height)
            return;

        layout.Height = height;
        navigationBar.LayoutParameters = layout;
    }

    // The height the Android theme gives an action bar, which is what MAUI builds the bar with.
    private static int GetPlatformNavigationBarHeight(Android.Content.Context context)
    {
        Android.Util.TypedValue value = new();
        if (context.Theme is null || !context.Theme.ResolveAttribute(Android.Resource.Attribute.ActionBarSize, value, true))
            return Android.Views.ViewGroup.LayoutParams.WrapContent;

        return Android.Util.TypedValue.ComplexToDimensionPixelOffset(value.Data, context.Resources?.DisplayMetrics);
    }
}
