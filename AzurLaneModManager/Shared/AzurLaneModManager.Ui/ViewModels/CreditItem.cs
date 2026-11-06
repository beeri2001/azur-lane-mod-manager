using System.Windows.Input;
using AzurLaneModManager.Mvvm;

namespace AzurLaneModManager.Ui.ViewModels;

/// <summary>
/// One credit on the credits page: the work's name, what the app uses it for, and its licence, whose full text shows when the licence row is tapped.
/// </summary>
public sealed class CreditItem : ObservableObject
{
    private bool _isLicenceOpen;

    public string Name { get; }

    /// <summary>
    /// What the app uses the work for and its version, for example "Icons · version 1.53.0".
    /// </summary>
    public string Detail { get; }

    /// <summary>
    /// The row that opens the licence, for example "Licence · MIT".
    /// </summary>
    public string LicenceTitle { get; }

    public string LicenceText { get; }

    public Uri ProjectUri { get; }

    /// <summary>
    /// Shows or hides the licence's text; its parameter is this item.
    /// Set by the view model that owns the item.
    /// </summary>
    public ICommand ToggleLicenceCommand { get; }

    /// <summary>
    /// Opens the work's website; its parameter is this item.
    /// Set by the view model that owns the item.
    /// </summary>
    public ICommand OpenWebsiteCommand { get; }

    public bool IsLicenceOpen
    {
        get => _isLicenceOpen;
        set => SetProperty(ref _isLicenceOpen, value);
    }

    public CreditItem(string name, string detail, string licenceTitle, string licenceText, Uri projectUri, ICommand toggleLicenceCommand, ICommand openWebsiteCommand)
    {
        Name = name;
        Detail = detail;
        LicenceTitle = licenceTitle;
        LicenceText = licenceText;
        ProjectUri = projectUri;
        ToggleLicenceCommand = toggleLicenceCommand;
        OpenWebsiteCommand = openWebsiteCommand;
    }
}
