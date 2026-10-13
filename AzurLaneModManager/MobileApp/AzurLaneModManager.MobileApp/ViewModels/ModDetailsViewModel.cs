using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.MobileApp.ModInstall;
using AzurLaneModManager.MobileApp.ModInstall.Exceptions;
using AzurLaneModManager.MobileApp.ShizukuAccess.Connection;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Services;

namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// The details of one mod. For now it shows what the catalog knows about the mod and, when something stopped the mod from being
/// installed, what the problem is. When the problem is that other installed mods use the same game files, the form offers to
/// replace them.
/// </summary>
public sealed class ModDetailsViewModel : ViewModelBase
{
    private readonly ModInstaller _modInstaller;
    private readonly IShizukuFormLauncher _shizukuFormLauncher;
    private readonly INavigationService _navigationService;
    private ModListItem? _item;
    private string? _problem;
    private IReadOnlyList<Mod> _conflicts = [];
    private string _description = string.Empty;
    private string _authors = string.Empty;
    private string _kind = string.Empty;
    private string _tags = string.Empty;
    private string _files = string.Empty;
    private string _replaceText = string.Empty;

    /// <summary>
    /// The card of the mod, for its name and its status, which stay up to date while the form is open.
    /// </summary>
    public ModListItem? Item
    {
        get => _item;
        private set => SetProperty(ref _item, value);
    }

    /// <summary>
    /// What stopped the mod from being installed, or null when there is no problem.
    /// </summary>
    public string? Problem
    {
        get => _problem;
        private set
        {
            if (SetProperty(ref _problem, value))
                OnPropertyChanged(nameof(HasProblem));
        }
    }

    public bool HasProblem => _problem is not null;

    public string Description
    {
        get => _description;
        private set => SetProperty(ref _description, value);
    }

    public string Authors
    {
        get => _authors;
        private set => SetProperty(ref _authors, value);
    }

    /// <summary>
    /// The kind of mod and the ship it is for, for example "Abercrombie (skin, static)".
    /// </summary>
    public string Kind
    {
        get => _kind;
        private set => SetProperty(ref _kind, value);
    }

    public string Tags
    {
        get => _tags;
        private set => SetProperty(ref _tags, value);
    }

    /// <summary>
    /// The game files the mod replaces, one per line.
    /// </summary>
    public string Files
    {
        get => _files;
        private set => SetProperty(ref _files, value);
    }

    /// <summary>
    /// Whether the form offers to replace the installed mods that are in the way.
    /// </summary>
    public bool CanReplace => _conflicts.Count > 0;

    public string ReplaceText
    {
        get => _replaceText;
        private set => SetProperty(ref _replaceText, value);
    }

    /// <summary>
    /// Remove the installed mods that are in the way and install this one.
    /// </summary>
    public AsyncRelayCommand ReplaceCommand { get; }

    public ModDetailsViewModel(ModInstaller modInstaller, IShizukuFormLauncher shizukuFormLauncher, INavigationService navigationService, IErrorReporter errorReporter) : base(errorReporter)
    {
        _modInstaller = modInstaller;
        _shizukuFormLauncher = shizukuFormLauncher;
        _navigationService = navigationService;

        ReplaceCommand = CreateAsyncCommand("Replacing installed mods", ReplaceAsync);
    }

    /// <summary>
    /// Fill the form with a mod, before it is shown. <paramref name="problem"/> is null when there is none, and
    /// <paramref name="conflicts"/> lists the installed mods that use the same game files.
    /// </summary>
    public void Show(ModListItem item, string? problem, IReadOnlyList<Mod> conflicts)
    {
        Mod mod = item.Mod;

        Item = item;
        Problem = problem;
        _conflicts = conflicts;
        OnPropertyChanged(nameof(CanReplace));
        ReplaceText = conflicts.Count == 0 ? string.Empty : DisplayableText.ModDetails.ReplaceAndInstall(DisplayableText.Common.QuotedNames(conflicts.Select(conflict => conflict.Name)));

        Description = string.IsNullOrWhiteSpace(mod.Description) ? DisplayableText.ModDetails.NoDescription : mod.Description;
        Authors = mod.Authors.Count == 0 ? DisplayableText.ModDetails.UnknownAuthors : string.Join(", ", mod.Authors);
        string kind = string.IsNullOrEmpty(mod.SubCategory) ? mod.Category : DisplayableText.ModDetails.Kind(mod.Category, mod.SubCategory);
        Kind = string.IsNullOrEmpty(mod.CharacterOrShip) ? kind : DisplayableText.Mod.Subject(mod.CharacterOrShip, kind);
        Tags = mod.Tags.Count == 0 ? DisplayableText.ModDetails.NoTags : string.Join(", ", mod.Tags);
        Files = string.Join(Environment.NewLine, mod.Files.Select(file => file.TargetPath));
    }

    private async Task ReplaceAsync()
    {
        if (_item is null)
            return;

        try
        {
            await _modInstaller.InstallAsync(_item.Mod, replaceConflicts: true);
        }
        catch (Exception exception) when (exception.IsGameFileAccessUnavailable())
        {
            // The form stays open under the Shizuku form, so the user can press the button again afterwards.
            await _shizukuFormLauncher.ShowAsync();

            return;
        }
        catch (Exception exception) when (exception is ModBusyException or ModNotFullySyncedException
            or ModInstallFailedException or ModUninstallFailedException or RequiresAzurLaneInstalledException or RequiresAzurLaneClosedException)
        {
            Problem = ModInstallExceptionMessages.Map.Describe(exception);

            return;
        }

        await _navigationService.PopAsync();
    }
}
