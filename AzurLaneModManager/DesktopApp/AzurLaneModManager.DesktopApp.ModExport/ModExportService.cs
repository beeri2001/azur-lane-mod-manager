using System.Collections.Concurrent;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.Mods.Directories;
using AzurLaneModManager.Mods.Files;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.MetadataFiles;
using AzurLaneModManager.Progress.Steps;
using AzurLaneModManager.Progress;

namespace AzurLaneModManager.DesktopApp.ModExport;

/// <summary>
/// Exports mods from the mod server into directories on this PC, in the suite's own format: each mod is a directory named after it, with its game files at their
///  places (<see cref="ModDirectoryLayout"/>), its unused files in the unused directory, its preview and its metadata file (<see cref="ModMetadataFile"/>).
/// One mod is exported into a directory of its own; several are a mod pack, a directory holding one such directory per mod.
/// An export whose directory exists already does not start, so nothing is overwritten.
/// The mods are exported one after the other, one progress step each; a mod that fails does not stop the others, and what it wrote is deleted.
/// </summary>
public sealed class ModExportService
{
    private const string PreviewTemporaryName = "preview.download";
    private const string DuplicateNameFormat = "{0} ({1})";
    private const string WorkingDirectoryNameFormat = ".almm-export-{0}";

    private readonly ModDownloadClient _modDownloadClient;
    private readonly ModMetadataFileWriter _metadataFileWriter;
    private readonly IProgressService _progressService;
    private readonly ModDirectoryLayout _modDirectoryLayout;
    // The names of the mods being exported, by the id their progress step carries, for the progress window.
    private readonly ConcurrentDictionary<Guid, string> _modNamesByStepId = new ConcurrentDictionary<Guid, string>();

    public ModExportService(
        ModDownloadClient modDownloadClient,
        ModMetadataFileWriter metadataFileWriter,
        IProgressService progressService,
        ModDirectoryLayout modDirectoryLayout)
    {
        _modDownloadClient = modDownloadClient;
        _metadataFileWriter = metadataFileWriter;
        _progressService = progressService;
        _modDirectoryLayout = modDirectoryLayout;
    }

    /// <summary>
    /// The directory an export of <paramref name="mods"/> into <paramref name="destinationDirectory"/> writes: the mod's own for one mod, the mod pack
    ///  <paramref name="modPackName"/>'s for several.
    /// </summary>
    public string GetExportDirectory(IReadOnlyList<Mod> mods, string destinationDirectory, string modPackName) =>
        Path.Combine(destinationDirectory, _modDirectoryLayout.GetSafeName(mods.Count == 1 ? mods[0].Name : modPackName));

    /// <summary>
    /// Why an export of <paramref name="mods"/> into <paramref name="destinationDirectory"/> would not start (<see cref="ModExportStatus.DirectoryUnwritable"/> when
    ///  the destination is not there, or not a full path, <see cref="ModExportStatus.DirectoryExists"/> when the export's directory is), or null when nothing stands in
    ///  its way yet.
    /// </summary>
    public ModExportStatus? FindRefusal(IReadOnlyList<Mod> mods, string destinationDirectory, string modPackName)
    {
        if (!IsDestination(destinationDirectory))
            return ModExportStatus.DirectoryUnwritable;

        return Exists(GetExportDirectory(mods, destinationDirectory, modPackName)) ? ModExportStatus.DirectoryExists : null;
    }

    /// <summary>
    /// The names of the mods' directories inside a mod pack, in the order of <paramref name="mods"/>: each mod's name made safe for a directory, and names that come
    ///  out the same then ("A:B" and "A_B") numbered, as the Explorer numbers copies ("A_B (2)").
    /// </summary>
    public IReadOnlyList<string> GetModDirectoryNames(IReadOnlyList<Mod> mods)
    {
        HashSet<string> takenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        List<string> names = [];
        foreach (Mod mod in mods)
        {
            string safeName = _modDirectoryLayout.GetSafeName(mod.Name);
            string name = safeName;
            for (int number = 2; !takenNames.Add(name); number++)
                name = string.Format(DuplicateNameFormat, safeName, number);

            names.Add(name);
        }

        return names;
    }

    /// <summary>
    /// Export <paramref name="mods"/> from <paramref name="api"/> into <paramref name="destinationDirectory"/>: one mod as its own directory, several as the mod pack
    ///  <paramref name="modPackName"/> (not used for one mod).
    /// </summary>
    public async Task<ModExportSummary> ExportAsync(DiscoveredApi api, IReadOnlyList<Mod> mods, string destinationDirectory, string modPackName)
    {
        string exportDirectory = GetExportDirectory(mods, destinationDirectory, modPackName);
        if (Exists(exportDirectory))
            return new ModExportSummary(ModExportStatus.DirectoryExists, exportDirectory, []);

        // Written under a name of its own and moved into place when done: a directory that appears meanwhile under the export's name is neither written into nor deleted.
        string workingDirectory = Path.Combine(destinationDirectory, string.Format(WorkingDirectoryNameFormat, Guid.NewGuid().ToString("N")));
        try
        {
            if (!IsDestination(destinationDirectory))
                return new ModExportSummary(ModExportStatus.DirectoryUnwritable, exportDirectory, []);

            Directory.CreateDirectory(workingDirectory);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return new ModExportSummary(ModExportStatus.DirectoryUnwritable, exportDirectory, []);
        }

        bool isModPack = mods.Count != 1;
        List<ModExportResult> results = [];
        List<Guid> stepIds = [];
        using ProgressOperation operation = _progressService.StartOperation(ModExportProgressKind.Export);
        try
        {
            List<ProgressStep> steps = [];
            foreach (Mod mod in mods)
            {
                Guid stepId = Guid.NewGuid();
                _modNamesByStepId[stepId] = mod.Name;
                stepIds.Add(stepId);
                steps.Add(operation.AddStep(stepId));
            }

            List<string> modDirectories = isModPack ? NameModDirectories(mods, workingDirectory) : [workingDirectory];
            for (int index = 0; index < mods.Count; index++)
            {
                ProgressStep step = steps[index];
                step.Start();
                ModExportOutcome outcome = await ExportModAsync(api, mods[index], modDirectories[index]);
                step.Finish();
                results.Add(new ModExportResult(mods[index], outcome));
            }
        }
        finally
        {
            foreach (Guid stepId in stepIds)
                _modNamesByStepId.TryRemove(stepId, out _);
        }

        // An export none of whose mods was exported is not left behind empty.
        if (results.All(result => result.Outcome != ModExportOutcome.Exported))
        {
            TryDeleteDirectory(workingDirectory);
            return new ModExportSummary(ModExportStatus.Done, exportDirectory, results);
        }

        return MoveIntoPlace(workingDirectory, exportDirectory, results);
    }

    /// <summary>
    /// The name of the mod whose export the progress step <paramref name="stepId"/> is; null when that step is not running.
    /// </summary>
    public string? FindModName(Guid stepId) =>
        _modNamesByStepId.GetValueOrDefault(stepId);

    private List<string> NameModDirectories(IReadOnlyList<Mod> mods, string exportDirectory)
    {
        IEnumerable<string> query =
            from name in GetModDirectoryNames(mods)
            select Path.Combine(exportDirectory, name);

        return query.ToList();
    }

    // The export's directory takes the finished export, unless something has taken its name meanwhile: then what was exported is deleted, as an export whose directory
    //  existed from the start writes nothing.
    private static ModExportSummary MoveIntoPlace(string workingDirectory, string exportDirectory, List<ModExportResult> results)
    {
        try
        {
            Directory.Move(workingDirectory, exportDirectory);
            return new ModExportSummary(ModExportStatus.Done, exportDirectory, results);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            TryDeleteDirectory(workingDirectory);
            ModExportStatus status = Exists(exportDirectory) ? ModExportStatus.DirectoryExists : ModExportStatus.DirectoryUnwritable;
            return new ModExportSummary(status, exportDirectory, []);
        }
    }

    // Nothing cancels an export: an OperationCanceledException from the client means the mod server did not answer in time, or stopped sending.
    private async Task<ModExportOutcome> ExportModAsync(DiscoveredApi api, Mod mod, string modDirectory)
    {
        try
        {
            Directory.CreateDirectory(modDirectory);
            foreach (ModFile file in mod.Files)
                await DownloadFileAsync(api, mod, file, modDirectory);

            foreach (ModUnusedFile file in mod.UnusedFiles)
                await DownloadUnusedFileAsync(api, mod, file, modDirectory);

            string? previewFileName = mod.HasPreviewImage ? await DownloadPreviewAsync(api, mod, modDirectory) : null;
            await _metadataFileWriter.WriteAsync(modDirectory, ModMetadataFile.Factory.ForMod(mod, previewFileName), CancellationToken.None);

            return ModExportOutcome.Exported;
        }
        // Before the files' catch: a connection lost while an answer is read is an IOException too (HttpIOException).
        catch (Exception exception) when (IsServerFailure(exception))
        {
            TryDeleteDirectory(modDirectory);
            return ModExportOutcome.Failed;
        }
        // A path that cannot be created at all (ArgumentException, NotSupportedException, a game path the layout does not take: InvalidDataException) counts as one not
        //  written too.
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or InvalidDataException)
        {
            TryDeleteDirectory(modDirectory);
            return ModExportOutcome.WriteFailed;
        }
    }

    // A file whose content is not what the catalog says is no export of the mod.
    private async Task DownloadFileAsync(DiscoveredApi api, Mod mod, ModFile file, string modDirectory)
    {
        string path = Path.Combine(modDirectory, _modDirectoryLayout.GetRelativeFilePath(file.TargetPath));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        string hash;
        await using (FileStream destination = File.Create(path))
            hash = await _modDownloadClient.DownloadFileAsync(api, mod.Id, file.Id, destination, CancellationToken.None);

        if (!string.Equals(hash, file.ContentHash, StringComparison.OrdinalIgnoreCase))
            throw new ModFileChangedException(file.TargetPath);
    }

    // Into the unused directory, at its path there, so it can never take the place of a game file, the preview or the metadata file.
    private async Task DownloadUnusedFileAsync(DiscoveredApi api, Mod mod, ModUnusedFile file, string modDirectory)
    {
        string path = Path.Combine(modDirectory, _modDirectoryLayout.GetRelativeUnusedFilePath(file.Path));
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        string hash;
        await using (FileStream destination = File.Create(path))
            hash = await _modDownloadClient.DownloadUnusedFileAsync(api, mod.Id, file.Id, destination, CancellationToken.None);

        if (!string.Equals(hash, file.ContentHash, StringComparison.OrdinalIgnoreCase))
            throw new ModFileChangedException(file.Path);
    }

    // The preview is named for what the mod server says it is ("preview.png"); returns its file name.
    private async Task<string> DownloadPreviewAsync(DiscoveredApi api, Mod mod, string modDirectory)
    {
        string temporaryPath = Path.Combine(modDirectory, PreviewTemporaryName);
        string? contentType;
        await using (FileStream destination = File.Create(temporaryPath))
            contentType = await _modDownloadClient.DownloadPreviewAsync(api, mod.Id, destination, CancellationToken.None);

        string fileName = ModDirectoryNames.PreviewFileName + _modDirectoryLayout.GetPreviewExtension(contentType);
        File.Move(temporaryPath, Path.Combine(modDirectory, fileName));

        return fileName;
    }

    private static void TryDeleteDirectory(string directory)
    {
        try
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Left behind: the export's results say the mod was not exported.
        }
    }

    private static bool Exists(string path) =>
        Directory.Exists(path) || File.Exists(path);

    // A relative path would be taken from wherever the app runs, not from what the user meant.
    private static bool IsDestination(string destinationDirectory) =>
        Path.IsPathFullyQualified(destinationDirectory) && Directory.Exists(destinationDirectory);

    private static bool IsServerFailure(Exception exception) =>
        exception is ModServerRefusedException or HttpRequestException or HttpIOException or OperationCanceledException or ModFileChangedException;

    // The mod server sent a file other than its catalog says.
    private sealed class ModFileChangedException : Exception
    {
        public ModFileChangedException(string targetPath)
            : base($"'{targetPath}' is not the file the catalog says.")
        {
        }
    }
}
