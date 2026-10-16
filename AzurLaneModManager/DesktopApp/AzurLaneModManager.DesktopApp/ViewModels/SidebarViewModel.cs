using System.Windows.Input;
using AzurLaneModManager.DesktopApp.Navigation;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Theme;

namespace AzurLaneModManager.DesktopApp.ViewModels;

/// <summary>
/// The sidebar: the sections to switch between, with the one that shows marked, and the mod server's state at the bottom.
/// </summary>
public sealed class SidebarViewModel : ViewModelBase
{
    private readonly SectionNavigator _sectionNavigator;

    /// <summary>
    /// Home, the mod library, import and settings, in that order.
    /// </summary>
    public IReadOnlyList<SidebarItem> Items { get; }

    public string ModServerState => DisplayableText.Desktop.ModServerNotConnected;

    public string ModServerHint => DisplayableText.Desktop.ModServerNotConnectedHint;

    /// <summary>
    /// The colour of the mod server's state, shown as a dot.
    /// </summary>
    public Color ModServerColor => AppColors.StatusNotInstalled;

    public SidebarViewModel(SectionNavigator sectionNavigator, IErrorReporter errorReporter, ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _sectionNavigator = sectionNavigator;

        ICommand selectCommand = CreateAsyncCommand<SidebarItem>("Opening a section", OpenSectionAsync);
        Items =
        [
            new SidebarItem(DesktopSection.Home, DisplayableText.Desktop.Home, AppIcons.House, selectCommand),
            new SidebarItem(DesktopSection.ModLibrary, DisplayableText.Desktop.ModLibrary, AppIcons.LayoutGrid, selectCommand),
            new SidebarItem(DesktopSection.Import, DisplayableText.Desktop.Import, AppIcons.Import, selectCommand),
            new SidebarItem(DesktopSection.Settings, DisplayableText.Desktop.Settings, AppIcons.Settings, selectCommand)
        ];

        MarkCurrentSection();
        _sectionNavigator.CurrentSectionChanged += OnCurrentSectionChanged;
    }

    private Task OpenSectionAsync(SidebarItem item) =>
        _sectionNavigator.ShowAsync(item.Section);

    private void OnCurrentSectionChanged(object? sender, EventArgs e) =>
        MarkCurrentSection();

    private void MarkCurrentSection()
    {
        foreach (SidebarItem item in Items)
            item.IsSelected = item.Section == _sectionNavigator.CurrentSection;
    }
}
