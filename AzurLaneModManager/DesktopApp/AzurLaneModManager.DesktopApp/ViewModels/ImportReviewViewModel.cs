using System.Windows.Input;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Services;

namespace AzurLaneModManager.DesktopApp.ViewModels;

/// <summary>
/// The review of an import: the mods the importer proposes for the chosen directory or file, and how many files and
/// directories it left out.
/// </summary>
public sealed class ImportReviewViewModel : ViewModelBase
{
    private readonly INavigationService _navigationService;
    private string _sourcePath = string.Empty;
    private string _summary = string.Empty;
    private IReadOnlyList<ProposedModItem> _mods = [];

    /// <summary>
    /// The directory or file the mods were read from.
    /// </summary>
    public string SourcePath
    {
        get => _sourcePath;
        private set => SetProperty(ref _sourcePath, value);
    }

    /// <summary>
    /// "14 mods found · 6 left out".
    /// </summary>
    public string Summary
    {
        get => _summary;
        private set => SetProperty(ref _summary, value);
    }

    public IReadOnlyList<ProposedModItem> Mods
    {
        get => _mods;
        private set => SetProperty(ref _mods, value);
    }

    /// <summary>
    /// Back to the import's start, uploading nothing.
    /// </summary>
    public ICommand CancelCommand { get; }

    public ImportReviewViewModel(INavigationService navigationService, IErrorReporter errorReporter, ICommandFailureHandler commandFailureHandler)
        : base(errorReporter, commandFailureHandler)
    {
        _navigationService = navigationService;

        CancelCommand = CreateAsyncCommand("Leaving the import review", _navigationService.PopAsync);
    }

    /// <summary>
    /// Fill the review with the <paramref name="plan"/> the importer made for <paramref name="sourcePath"/>, before it is
    /// shown.
    /// </summary>
    public void Show(string sourcePath, ImportPlan plan)
    {
        SourcePath = sourcePath;
        Mods = plan.Mods.Select(proposedMod => new ProposedModItem(proposedMod)).ToList();
        Summary = DisplayableText.Import.Found(plan.Mods.Count, plan.Issues.Count);
    }
}
