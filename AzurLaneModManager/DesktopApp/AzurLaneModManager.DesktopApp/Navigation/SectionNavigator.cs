using AzurLaneModManager.DesktopApp.Pages;
using AzurLaneModManager.DesktopApp.Pages.Home;
using AzurLaneModManager.DesktopApp.Pages.Import;
using AzurLaneModManager.DesktopApp.Pages.Library;
using AzurLaneModManager.Events;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.DesktopApp.Navigation;

/// <summary>
/// Switches the window between the sections of the sidebar.
/// Each section is a stack of pages of its own, so a section the user comes back to shows what it showed when they left it; choosing the section that shows already
///  goes back to its first page.
/// </summary>
public sealed class SectionNavigator
{
    private readonly IServiceProvider _services;
    private readonly IEventBus _eventBus;
    private readonly Dictionary<DesktopSection, NavigationPage> _sectionPages = [];
    private FlyoutPage? _shellPage;

    public DesktopSection CurrentSection { get; private set; } = DesktopSection.Home;

    /// <summary>
    /// Another section shows now (<see cref="CurrentSection"/>).
    /// </summary>
    public event EventHandler? CurrentSectionChanged;

    public SectionNavigator(IServiceProvider services, IEventBus eventBus)
    {
        _services = services;
        _eventBus = eventBus;
    }

    /// <summary>
    /// Show the sections in the window's page, starting with <see cref="CurrentSection"/>.
    /// </summary>
    public void Attach(FlyoutPage shellPage)
    {
        _shellPage = shellPage;
        shellPage.Detail = GetSectionPage(CurrentSection);
    }

    /// <summary>
    /// Show <paramref name="section"/>, or go back to its first page when it shows already.
    /// A page with unsaved changes (<see cref="ILeaveConfirmation"/>) is only left for the first page when the user agrees; another section keeps its pages, changes and all.
    /// </summary>
    public Task ShowAsync(DesktopSection section) =>
        MainThread.InvokeOnMainThreadAsync(() => SwitchToSectionAsync(section));

    /// <summary>
    /// Show <paramref name="section"/> at its first page, also when it shows already or kept other pages from before, to open a page of it from elsewhere.
    /// </summary>
    public Task ShowFirstPageAsync(DesktopSection section) =>
        MainThread.InvokeOnMainThreadAsync(async () =>
        {
            if (section != CurrentSection)
                await SwitchToSectionAsync(section);

            // The section shows now, so this goes back to its first page.
            await SwitchToSectionAsync(section);
        });

    /// <summary>
    /// What would be lost in the pages of every section if the app closed now, also those of sections that do not show.
    /// </summary>
    public IReadOnlyList<string> GetUnsavedChanges()
    {
        IEnumerable<string> query =
            from sectionPage in _sectionPages.Values
            from page in sectionPage.Navigation.NavigationStack
            let unsavedChanges = (page as ILeaveConfirmation)?.UnsavedChanges
            where unsavedChanges is not null
            select unsavedChanges;

        return query.ToList();
    }

    private async Task SwitchToSectionAsync(DesktopSection section)
    {
        FlyoutPage shellPage = _shellPage
            ?? throw new InvalidOperationException("The window has no page to show the sections in yet.");

        if (section == CurrentSection)
        {
            INavigation navigation = shellPage.Detail.Navigation;
            if (navigation.NavigationStack.LastOrDefault() is ILeaveConfirmation page && !await page.ConfirmLeaveAsync())
                return;

            await navigation.PopToRootAsync();
            return;
        }

        CurrentSection = section;
        shellPage.Detail = GetSectionPage(section);
        CurrentSectionChanged?.Invoke(this, EventArgs.Empty);
        _eventBus.Publish(new DesktopSectionShown(section));
    }

    private NavigationPage GetSectionPage(DesktopSection section)
    {
        if (_sectionPages.TryGetValue(section, out NavigationPage? sectionPage))
            return sectionPage;

        sectionPage = new NavigationPage(CreateFirstPage(section));
        // A section page lives as long as the app, and keeps its views while another section shows.
        // By default the flyout page disconnects the handlers of the detail it replaces, and the section was built again when it came back: its lists started at the top
        //  and loaded their pictures again.
        HandlerProperties.SetDisconnectPolicy(sectionPage, HandlerDisconnectPolicy.Manual);
        // What shows behind a page while it slides in or out: the page colour, so the dark theme does not flash white.
        sectionPage.SetAppThemeColor(VisualElement.BackgroundColorProperty, AppColors.PageBackgroundLight, AppColors.PageBackgroundDark);
        _sectionPages[section] = sectionPage;

        return sectionPage;
    }

    // The sections that are not built yet show what is still to come.
    private Page CreateFirstPage(DesktopSection section) =>
        section switch
        {
            DesktopSection.Home => _services.GetRequiredService<HomePage>(),
            DesktopSection.ModLibrary => _services.GetRequiredService<ModLibraryPage>(),
            DesktopSection.Import => _services.GetRequiredService<ImportPage>(),
            DesktopSection.Settings => _services.GetRequiredService<SettingsPage>(),
            _ => new SectionPlaceholderPage(section)
        };
}
