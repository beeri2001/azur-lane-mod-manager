using System.Collections.Concurrent;
using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.DisplayedTexts;
using AzurLaneModManager.Events;
using AzurLaneModManager.MobileApp.GameFileImport;
using AzurLaneModManager.MobileApp.ModInstall;
using AzurLaneModManager.MobileApp.ModSync;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Data;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Progress.Snapshots;
using AzurLaneModManager.Progress.Ui;

namespace AzurLaneModManager.MobileApp.ViewModels;

/// <summary>
/// The progress window's texts for the jobs of the mobile app's features: a title per kind of job, naming the mod when the job is about one, and a count of what
///  the job works through (files or mods) where its steps are those.
/// A job without a count shows only its bar.
/// Under the bar, a line says what the job works on right now: the mod it downloads or checks, or the file it writes or removes.
/// </summary>
public sealed class ProgressTexts : IProgressTexts
{
    private const string AssetBundlesPrefix = $"{AzurLaneFileConstants.AssetBundlesDirectory}/";

    private static readonly Dictionary<Enum, string> TitlesByKind = new Dictionary<Enum, string>
    {
        [ModSyncProgressKind.Sync] = DisplayableText.Progress.SyncingLibrary,
        [ModInstallProgressKind.Install] = DisplayableText.Progress.InstallingMod,
        [ModInstallProgressKind.Uninstall] = DisplayableText.Progress.UninstallingMod,
        [ModInstallProgressKind.InstallGroup] = DisplayableText.Progress.InstallingFavourites,
        [ModInstallProgressKind.UninstallGroup] = DisplayableText.Progress.UninstallingFavourites,
        [ModInstallProgressKind.VerifyInstalled] = DisplayableText.Progress.FindingInstalledMods,
        [GameFileImportProgressKind.Scan] = DisplayableText.Progress.ScanningGameFiles,
        [GameFileImportProgressKind.Send] = DisplayableText.Progress.SendingGameFiles
    };

    private static readonly Dictionary<Enum, Func<string, string>> TitlesWithModNameByKind = new Dictionary<Enum, Func<string, string>>
    {
        [ModInstallProgressKind.Install] = DisplayableText.Progress.Installing,
        [ModInstallProgressKind.Uninstall] = DisplayableText.Progress.Uninstalling
    };

    private static readonly Dictionary<Enum, Func<ProgressSnapshot, string?>> CountsByKind = new Dictionary<Enum, Func<ProgressSnapshot, string?>>
    {
        [ModSyncProgressKind.Sync] = DescribeDownloadedFiles,
        // One step per file written or removed, also those of a replaced mod.
        [ModInstallProgressKind.Install] = DescribeFiles,
        [ModInstallProgressKind.Uninstall] = DescribeFiles,
        [ModInstallProgressKind.InstallGroup] = DescribeMods,
        [ModInstallProgressKind.UninstallGroup] = DescribeMods,
        [ModInstallProgressKind.VerifyInstalled] = DescribeMods,
        [GameFileImportProgressKind.Send] = DescribeFiles
    };

    private readonly ModCatalogStore _modCatalogStore;
    private readonly IErrorReporter _errorReporter;
    // The names of the mods in the local catalog, by id: a job only carries its mod's id, and the window asks for its texts without waiting.
    // Read on the main thread, filled from the background.
    private readonly ConcurrentDictionary<Guid, string> _modNames = new ConcurrentDictionary<Guid, string>();
    // What a step does follows from the group it is in; a step in an Install operation itself writes a file.
    private readonly Dictionary<Enum, Func<ProgressStepSnapshot, string?>> _detailsByGroupKind;

    public ProgressTexts(ModCatalogStore modCatalogStore, IEventBus eventBus, IErrorReporter errorReporter)
    {
        _modCatalogStore = modCatalogStore;
        _errorReporter = errorReporter;

        _detailsByGroupKind = new Dictionary<Enum, Func<ProgressStepSnapshot, string?>>
        {
            [ModSyncProgressKind.ModList] = _ => DisplayableText.Progress.FetchingModList,
            [ModSyncProgressKind.Catalog] = _ => DisplayableText.Progress.UpdatingLibrary,
            [ModSyncProgressKind.Downloads] = step => DescribeWithModName(step, DisplayableText.Progress.Downloading),
            [ModInstallProgressKind.Install] = step => DescribeWithFilePath(step, DisplayableText.Progress.Writing),
            [ModInstallProgressKind.Uninstall] = step => DescribeWithFilePath(step, DisplayableText.Progress.Removing),
            [ModInstallProgressKind.InstallGroup] = step => DescribeWithModName(step, DisplayableText.Progress.Installing),
            [ModInstallProgressKind.UninstallGroup] = step => DescribeWithModName(step, DisplayableText.Progress.Uninstalling),
            [ModInstallProgressKind.VerifyInstalled] = step => DescribeWithModName(step, DisplayableText.Progress.Checking),
            // The scan's first step lists the game's files and reads the hash lists; every other step reads one file.
            [GameFileImportProgressKind.Scan] = step => DescribeWithFilePath(step, DisplayableText.Progress.Reading) ?? DisplayableText.Progress.ListingGameFiles,
            [GameFileImportProgressKind.Send] = step => DescribeWithFilePath(step, DisplayableText.Progress.Sending)
        };

        // Only a sync changes the local catalog, and it says how; it lives as long as the app, like this subscription.
        eventBus.Subscribe<ModCatalogChanged>(OnModCatalogChanged);
        Task.Run(LoadModNamesAsync);
    }

    /// <summary>
    /// What the job does; a job about one mod names it ("Installing Belfast · Maid") once its name is known.
    /// </summary>
    public string DescribeOperation(ProgressSnapshot operation)
    {
        if (operation.ModId is Guid modId
            && _modNames.TryGetValue(modId, out string? modName)
            && TitlesWithModNameByKind.TryGetValue(operation.Kind, out Func<string, string>? describeWithName))
        {
            return describeWithName(modName);
        }

        return TitlesByKind.GetValueOrDefault(operation.Kind, DisplayableText.Progress.UnknownJob);
    }

    public string? DescribeCount(ProgressSnapshot operation) =>
        CountsByKind.TryGetValue(operation.Kind, out Func<ProgressSnapshot, string?>? describe) ? describe(operation) : null;

    public string? DescribeDetail(ProgressSnapshot operation)
    {
        ProgressStepSnapshot? step = operation.CurrentStep;
        if (step is null || !_detailsByGroupKind.TryGetValue(step.GroupKind, out Func<ProgressStepSnapshot, string?>? describe))
            return null;

        return describe(step);
    }

    private async Task LoadModNamesAsync()
    {
        try
        {
            IReadOnlyList<Mod> mods = await _modCatalogStore.GetModsAsync();
            foreach (Mod mod in mods)
                _modNames[mod.Id] = mod.Name;
        }
        catch (Exception exception)
        {
            // The titles stay general ("Installing a mod") without the names.
            _errorReporter.Report(exception, "Reading the mod names for the progress window");
        }
    }

    private void OnModCatalogChanged(ModCatalogChanged catalogChange)
    {
        foreach (Mod mod in catalogChange.AddedMods.Concat(catalogChange.ChangedMods))
            _modNames[mod.Id] = mod.Name;

        foreach (Mod mod in catalogChange.RemovedMods)
            _modNames.TryRemove(mod.Id, out _);
    }

    // Null while the mod's name is not known.
    private string? DescribeWithModName(ProgressStepSnapshot step, Func<string, string> describe) =>
        step.ModId is Guid modId && _modNames.TryGetValue(modId, out string? modName) ? describe(modName) : null;

    // Every mod file is in the AssetBundles directory, so the line leaves it out ("painting/belfast_tex").
    private static string? DescribeWithFilePath(ProgressStepSnapshot step, Func<string, string> describe)
    {
        if (step.FilePath is null)
            return null;

        string shownPath = step.FilePath.StartsWith(AssetBundlesPrefix, StringComparison.OrdinalIgnoreCase) ? step.FilePath[AssetBundlesPrefix.Length..] : step.FilePath;

        return describe(shownPath);
    }

    // The sync counts only its downloads: fetching the mod list and updating the catalog are not files.
    private static string? DescribeDownloadedFiles(ProgressSnapshot operation)
    {
        ProgressSnapshot? downloads = operation.Groups.FirstOrDefault(group => group.Kind is ModSyncProgressKind.Downloads);

        return downloads is null ? null : DescribeFiles(downloads);
    }

    private static string? DescribeFiles(ProgressSnapshot group) =>
        group.TotalCount == 0 ? null : DisplayableText.Progress.FileCount(group.DoneCount, group.TotalCount);

    private static string? DescribeMods(ProgressSnapshot group) =>
        group.TotalCount == 0 ? null : DisplayableText.Progress.ModCount(group.DoneCount, group.TotalCount);
}
