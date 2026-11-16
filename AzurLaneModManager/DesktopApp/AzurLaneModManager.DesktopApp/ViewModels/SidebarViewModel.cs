using System.Windows.Input;
using AzurLaneModManager.DesktopApp.Navigation;
using AzurLaneModManager.DesktopApp.ViewModels.Home;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Theme;
using AzurLaneModManager.Ui.ViewModels;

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

    /// <summary>
    /// The mod server's state, as the box at the bottom shows it: the same card as the home page's, without its title.
    /// </summary>
    public StatusCard ModServerCard { get; }

    public SidebarViewModel(
        SectionNavigator sectionNavigator,
        ModServerCardViewModel modServerCard,
        IErrorReporter errorReporter,
        ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _sectionNavigator = sectionNavigator;

        ModServerCard = modServerCard.Card;
        ICommand selectCommand = CreateAsyncCommand<SidebarItem>(DisplayableText.Actions.Navigation.OpenSection, OpenSectionAsync);
        Items = new SidebarItem[]
        {
            new SidebarItem(DesktopSection.Home, DisplayableText.Desktop.Home, AppIcons.House, selectCommand),
            new SidebarItem(DesktopSection.ModLibrary, DisplayableText.Desktop.ModLibrary, AppIcons.LayoutGrid, selectCommand),
            new SidebarItem(DesktopSection.Import, DisplayableText.Desktop.Import, AppIcons.FolderInput, selectCommand),
            new SidebarItem(DesktopSection.Settings, DisplayableText.Desktop.Settings, AppIcons.Settings, selectCommand)
        };

        _sectionNavigator.CurrentSectionChanged += OnCurrentSectionChanged;
        MarkCurrentSection();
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
