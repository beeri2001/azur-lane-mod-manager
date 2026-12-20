using System.Collections.Concurrent;
using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.Mods.Directories;
using AzurLaneModManager.Mods.Files;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Data;
using AzurLaneModManager.Mods.Edits;
using AzurLaneModManager.Mods.Groups;

namespace AzurLaneModManager.Api.Edits;

/// <summary>
/// Changes a mod in steps, like a draft adds one: start an edit (the mod as it should be afterwards), one request per new file and new unused file (and one each
///  for a new preview and a new card image), then commit.
/// Until the commit the mod stays as it is, so phones can keep downloading it; the new files wait in the mod's <see cref="ModDirectoryNames.EditDirectoryName"/> directory.
/// An edit is kept in memory only (an edit lost to a restart leaves the mod as it was), and a mod has one edit at a time.
/// </summary>
public sealed class ModEditService
{
    private readonly ModCatalogStore _modCatalogStore;
    private readonly ModDraftStore _modDraftStore;
    private readonly ModGroupStore _modGroupStore;
    private readonly ModLibraryStorage _modLibraryStorage;
    private readonly ModDirectoryLayout _modDirectoryLayout;
    private readonly ILogger<ModEditService> _logger;
    private readonly ConcurrentDictionary<Guid, ModEdit> _edits = [];

    public ModEditService(
        ModCatalogStore modCatalogStore,
        ModDraftStore modDraftStore,
        ModGroupStore modGroupStore,
        ModLibraryStorage modLibraryStorage,
        ModDirectoryLayout modDirectoryLayout,
        ILogger<ModEditService> logger)
    {
        _modCatalogStore = modCatalogStore;
        _modDraftStore = modDraftStore;
        _modGroupStore = modGroupStore;
        _modLibraryStorage = modLibraryStorage;
        _modDirectoryLayout = modDirectoryLayout;
        _logger = logger;
    }

    /// <summary>
    /// Check the mod as it should be afterwards and open an edit for it.
    /// </summary>
    /// <exception cref="ModEditException">
    /// The mod is unknown or already being edited, the name is taken, the edit is not valid, or what an earlier edit left could not be deleted.
    /// </exception>
    public async Task StartAsync(Guid modId, ModEditStart start, CancellationToken cancellationToken = default)
    {
        Mod mod = await GetModAsync(modId, cancellationToken);

        if (_edits.ContainsKey(modId))
            throw new ModEditException(ModEditRefusal.AlreadyEdited);

        ModEditStart checkedStart = CheckStart(start, mod);
        List<string> keptFilePaths = FindKeptFilePaths(mod, checkedStart.KeptFilePaths);
        List<string> removedFilePaths = FindRemovedFilePaths(mod, keptFilePaths, checkedStart.UploadedFilePaths);
        List<string> removedUnusedFilePaths = FindRemovedUnusedFilePaths(mod, checkedStart.RemovedUnusedFilePaths);

        await CheckNameIsFreeAsync(modId, checkedStart.Name, cancellationToken);

        ModEdit edit = new ModEdit(checkedStart, keptFilePaths, removedFilePaths, removedUnusedFilePaths);
        if (!_edits.TryAdd(modId, edit))
            throw new ModEditException(ModEditRefusal.AlreadyEdited);

        // What an edit lost to a restart had stored is in the way of this one.
        try
        {
            _modLibraryStorage.DeleteEdit(mod);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _edits.TryRemove(modId, out _);
            _logger.LogWarning(exception, "What an earlier edit of a mod left could not be deleted, so a new edit was refused.");

            throw new ModEditException(ModEditRefusal.FilesInUse, exception);
        }
    }

    /// <summary>
    /// Store the new content of one of the files the edit announced, hashing it while it is written.
    /// Sending a file again replaces it.
    /// </summary>
    /// <exception cref="ModEditException">
    /// The mod is not being edited, the edit did not announce the file, or it is being committed.
    /// </exception>
    public async Task<ModEditFile> SaveFileAsync(Guid modId, string targetPath, Stream content, CancellationToken cancellationToken = default)
    {
        ModEdit edit = GetEdit(modId);
        string uploadedPath = edit.FindUploadedPath(targetPath)
            ?? throw new ModEditException(ModEditRefusal.NotAnnounced);
        Mod mod = await GetModAsync(modId, cancellationToken);

        edit.Activity.EnterRequest();
        try
        {
            RefuseWhenCommitting(edit);

            (string hash, long length) = await _modLibraryStorage.SaveEditFileAsync(mod, uploadedPath, content, cancellationToken);
            ModEditFile file = new ModEditFile { TargetPath = uploadedPath, ContentHash = hash, ContentLength = length };
            edit.MarkFileReceived(file);

            return file;
        }
        finally
        {
            edit.Activity.LeaveRequest();
        }
    }

    /// <summary>
    /// Store the content of one of the unused files the edit announced, hashing it while it is written.
    /// Sending a file again replaces it.
    /// </summary>
    /// <exception cref="ModEditException">
    /// The mod is not being edited, the edit did not announce the file, or it is being committed.
    /// </exception>
    public async Task<ModEditUnusedFile> SaveUnusedFileAsync(Guid modId, string path, Stream content, CancellationToken cancellationToken = default)
    {
        ModEdit edit = GetEdit(modId);
        string uploadedPath = edit.FindUploadedUnusedPath(path)
            ?? throw new ModEditException(ModEditRefusal.NotAnnounced);
        Mod mod = await GetModAsync(modId, cancellationToken);

        edit.Activity.EnterRequest();
        try
        {
            RefuseWhenCommitting(edit);

            (string hash, long length) = await _modLibraryStorage.SaveEditUnusedFileAsync(mod, uploadedPath, content, cancellationToken);
            ModEditUnusedFile file = new ModEditUnusedFile { Path = uploadedPath, ContentHash = hash, ContentLength = length };
            edit.MarkUnusedFileReceived(file);

            return file;
        }
        finally
        {
            edit.Activity.LeaveRequest();
        }
    }

    /// <summary>
    /// Store the new preview image, when the edit replaces the preview.
    /// </summary>
    /// <exception cref="ModEditException">
    /// The mod is not being edited, the edit does not replace the preview or the image is not a PNG or a JPEG, or it is being committed.
    /// </exception>
    public async Task SavePreviewAsync(Guid modId, Stream content, CancellationToken cancellationToken = default)
    {
        ModEdit edit = GetEdit(modId);

        if (edit.Start.PreviewChange != ModPreviewChange.Replace)
            throw new ModEditException(ModEditRefusal.NotAnnounced);

        Mod mod = await GetModAsync(modId, cancellationToken);

        edit.Activity.EnterRequest();
        try
        {
            RefuseWhenCommitting(edit);

            await _modLibraryStorage.SaveEditPreviewAsync(mod, content, cancellationToken);
            edit.MarkPreviewReceived();
        }
        catch (InvalidDataException exception)
        {
            throw new ModEditException(ModEditRefusal.InvalidImage, exception);
        }
        finally
        {
            edit.Activity.LeaveRequest();
        }
    }

    /// <summary>
    /// Store the new card image, when the edit replaces the card image.
    /// </summary>
    /// <exception cref="ModEditException">
    /// The mod is not being edited, the edit does not replace the card image or the image is not a PNG or a JPEG, or it is being committed.
    /// </exception>
    public async Task SaveCardImageAsync(Guid modId, Stream content, CancellationToken cancellationToken = default)
    {
        ModEdit edit = GetEdit(modId);

        if (edit.Start.CardImageChange != ModPreviewChange.Replace)
            throw new ModEditException(ModEditRefusal.NotAnnounced);

        Mod mod = await GetModAsync(modId, cancellationToken);

        edit.Activity.EnterRequest();
        try
        {
            RefuseWhenCommitting(edit);

            await _modLibraryStorage.SaveEditCardImageAsync(mod, content, cancellationToken);
            edit.MarkCardImageReceived();
        }
        catch (InvalidDataException exception)
        {
            throw new ModEditException(ModEditRefusal.InvalidImage, exception);
        }
        finally
        {
            edit.Activity.LeaveRequest();
        }
    }

    /// <summary>
    /// Finish the edit: every announced file (and the new preview and card image) must have arrived.
    /// The mod's files and its catalog entry are changed, and its <see cref="Mod.Revision"/> goes up, so the phones fetch it again.
    /// When a file cannot be changed (in use), the edit stays open and the commit can be tried again.
    /// Mods that change the same game files in a group that does not allow that leave the group when <paramref name="agreedGroupOverlaps"/> has all of them.
    /// </summary>
    /// <exception cref="ModEditException">
    /// The mod is not being edited or is gone, a file is still being received or the edit is being committed, something is missing, the name or its directory was taken
    ///  in the meantime, mods would have to leave a group without the user having agreed, or a file could not be changed.
    /// </exception>
    public async Task<Mod> CommitAsync(Guid modId, IReadOnlyList<ModGroupOverlap> agreedGroupOverlaps, CancellationToken cancellationToken = default)
    {
        ModEdit edit = GetEdit(modId);

        if (edit.Activity.IsBusy)
            throw new ModEditException(ModEditRefusal.FileArriving);

        if (!edit.Activity.TryStartCommit())
            throw new ModEditException(ModEditRefusal.Busy);

        try
        {
            CheckEverythingArrived(edit);

            Mod? mod = await _modCatalogStore.GetModAsync(modId, cancellationToken);
            if (mod is null)
            {
                _edits.TryRemove(modId, out _);

                throw new ModEditException(ModEditRefusal.ModNotFound);
            }

            await CheckNameIsFreeAsync(modId, edit.Start.Name, cancellationToken);

            if (_modLibraryStorage.IsRenameBlocked(mod, edit.Start.Name))
                throw new ModEditException(ModEditRefusal.DirectoryTaken);

            // Saving checks this again; checked here too, so the mod's files are not touched when the user has to be asked first.
            IEnumerable<string> addedTargetPathQuery =
                from path in edit.Start.UploadedFilePaths
                where mod.Files.All(file => file.TargetPath != path)
                select path;

            List<string> addedTargetPaths = addedTargetPathQuery.ToList();
            IReadOnlyList<ModGroupOverlap> overlaps = await _modGroupStore.FindEditOverlapsAsync(modId, addedTargetPaths, cancellationToken);
            if (!overlaps.All(overlap => overlap.IsCoveredBy(agreedGroupOverlaps)))
                throw new ModEditException(ModEditRefusal.OverlapsInGroup, overlaps);

            AppliedModEdit appliedEdit = ApplyToFiles(mod, edit);
            Mod editedMod = CreateEditedMod(mod, edit);

            try
            {
                IReadOnlyList<ModGroupOverlap> refusedOverlaps = await _modCatalogStore.SaveEditedModAsync(editedMod, agreedGroupOverlaps, cancellationToken);
                if (refusedOverlaps.Count > 0)
                    throw new ModEditException(ModEditRefusal.OverlapsInGroup, refusedOverlaps);
            }
            catch
            {
                RevertFiles(appliedEdit);

                throw;
            }

            _edits.TryRemove(modId, out _);
            FinishFiles(appliedEdit);

            return await _modCatalogStore.GetModAsync(modId, cancellationToken) ?? editedMod;
        }
        catch
        {
            edit.Activity.FailCommit();

            throw;
        }
    }

    /// <summary>
    /// Give an edit up: what it received is deleted and the mod stays as it was.
    /// </summary>
    /// <exception cref="ModEditException">
    /// The mod is not being edited, the edit is receiving a file or being committed, or what it received could not be deleted.
    /// </exception>
    public async Task CancelAsync(Guid modId, CancellationToken cancellationToken = default)
    {
        ModEdit edit = GetEdit(modId);

        if (edit.Activity.IsBusy || edit.Activity.IsClaimed)
            throw new ModEditException(ModEditRefusal.Busy);

        Mod? mod = await _modCatalogStore.GetModAsync(modId, cancellationToken);
        if (mod is not null)
        {
            try
            {
                _modLibraryStorage.DeleteEdit(mod);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                _logger.LogWarning(exception, "What a cancelled edit received could not be deleted.");

                throw new ModEditException(ModEditRefusal.FilesInUse, exception);
            }
        }

        _edits.TryRemove(modId, out _);
    }

    private async Task<Mod> GetModAsync(Guid modId, CancellationToken cancellationToken) =>
        await _modCatalogStore.GetModAsync(modId, cancellationToken)
            ?? throw new ModEditException(ModEditRefusal.ModNotFound);

    private ModEdit GetEdit(Guid modId) =>
        _edits.GetValueOrDefault(modId)
            ?? throw new ModEditException(ModEditRefusal.NotEdited);

    private async Task CheckNameIsFreeAsync(Guid modId, string name, CancellationToken cancellationToken)
    {
        Mod? modWithName = await _modCatalogStore.FindModByNameAsync(name, cancellationToken);
        bool isTakenByMod = modWithName is not null && modWithName.Id != modId;

        if (isTakenByMod || await _modDraftStore.DraftNameExistsAsync(name, cancellationToken))
            throw new ModEditException(ModEditRefusal.NameTaken);
    }

    private AppliedModEdit ApplyToFiles(Mod mod, ModEdit edit)
    {
        try
        {
            return _modLibraryStorage.ApplyEdit(
                mod,
                edit.Start.Name,
                edit.Start.UploadedFilePaths,
                edit.RemovedFilePaths,
                edit.Start.UploadedUnusedFilePaths,
                edit.RemovedUnusedFilePaths,
                edit.Start.PreviewChange,
                edit.Start.CardImageChange);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "The files of an edited mod could not be changed; the edit stays for another commit.");

            throw new ModEditException(ModEditRefusal.FilesInUse, exception);
        }
    }

    // The catalog's failure is why the commit failed, so a revert that fails too is only logged, and the catalog's exception goes to the client.
    // The mod's directory is then left partly edited while the catalog describes the mod as it was.
    private void RevertFiles(AppliedModEdit appliedEdit)
    {
        try
        {
            _modLibraryStorage.RevertEdit(appliedEdit);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogError(exception, "The catalog could not be changed for an edit, and the edit of the mod's directory {ModDirectory} could not be undone.", appliedEdit.ModDirectory);
        }
    }

    // The catalog has the edit already, so the commit stands; what could not be deleted is in the edit's directory, which the mod's next edit deletes before it starts.
    private void FinishFiles(AppliedModEdit appliedEdit)
    {
        try
        {
            _modLibraryStorage.FinishEdit(appliedEdit);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "An edit was committed, but what it left in the mod's directory could not be deleted.");
        }
    }

    // The metadata is checked as a draft's is; the files must be one or more, and none of them twice.
    // A card image is created from the preview, so a new one needs a preview, and one kept while its preview changes goes with it.
    private ModEditStart CheckStart(ModEditStart start, Mod mod)
    {
        string name = start.Name.Trim();
        if (name.Length == 0)
            throw new ModEditException(ModEditRefusal.MissingName);

        if (string.IsNullOrWhiteSpace(start.Category))
            throw new ModEditException(ModEditRefusal.MissingCategory);

        if (!Enum.IsDefined(start.PreviewChange))
            throw new ModEditException(ModEditRefusal.UnknownImageChange);

        if (!Enum.IsDefined(start.CardImageChange))
            throw new ModEditException(ModEditRefusal.UnknownImageChange);

        if (start.PreviewPlacement is null || !start.PreviewPlacement.IsWithinLimits())
            throw new ModEditException(ModEditRefusal.PlacementOutOfLimits);

        bool hasPreviewAfterwards = start.PreviewChange == ModPreviewChange.Replace || (start.PreviewChange == ModPreviewChange.Keep && mod.HasPreviewImage);
        if (start.CardImageChange == ModPreviewChange.Replace && !hasPreviewAfterwards)
            throw new ModEditException(ModEditRefusal.CardImageWithoutPreview);

        ModPreviewChange cardImageChange = start.PreviewChange != ModPreviewChange.Keep && start.CardImageChange == ModPreviewChange.Keep
            ? ModPreviewChange.Remove
            : start.CardImageChange;

        if (start.KeptFilePaths.Count + start.UploadedFilePaths.Count == 0)
            throw new ModEditException(ModEditRefusal.NoFiles);

        List<string> uploadedFilePaths = CheckUploadedFilePaths(start.UploadedFilePaths);

        foreach (string keptPath in start.KeptFilePaths)
        {
            if (uploadedFilePaths.Contains(keptPath, StringComparer.OrdinalIgnoreCase))
                throw new ModEditException(ModEditRefusal.ContradictoryPaths);
        }

        List<string> uploadedUnusedFilePaths = CheckUploadedUnusedFilePaths(start.UploadedUnusedFilePaths, mod);

        foreach (string removedPath in start.RemovedUnusedFilePaths)
        {
            if (uploadedUnusedFilePaths.Contains(removedPath, StringComparer.OrdinalIgnoreCase))
                throw new ModEditException(ModEditRefusal.ContradictoryPaths);
        }

        ModEditStart checkedStart = new ModEditStart
        {
            KeptFilePaths = start.KeptFilePaths.ToList(),
            UploadedFilePaths = uploadedFilePaths,
            RemovedUnusedFilePaths = start.RemovedUnusedFilePaths.ToList(),
            UploadedUnusedFilePaths = uploadedUnusedFilePaths,
            PreviewChange = start.PreviewChange,
            CardImageChange = cardImageChange,
            PreviewPlacement = start.PreviewPlacement.Copy()
        };
        checkedStart.CopyDetailsFrom(start);
        checkedStart.Name = name;
        checkedStart.Category = checkedStart.Category.Trim();
        checkedStart.ShipOrCharacterIds = checkedStart.ShipOrCharacterIds.Distinct().ToList();

        return checkedStart;
    }

    // A path that would leave the mod's directory, or that is announced twice, is refused before anything is stored.
    private List<string> CheckUploadedFilePaths(IEnumerable<string> announcedPaths)
    {
        List<string> filePaths = [];

        foreach (string path in announcedPaths)
        {
            try
            {
                _modDirectoryLayout.GetRelativeFilePath(path);
            }
            catch (InvalidDataException exception)
            {
                throw new ModEditException(ModEditRefusal.InvalidPath, exception);
            }

            if (filePaths.Contains(path, StringComparer.OrdinalIgnoreCase))
                throw new ModEditException(ModEditRefusal.AnnouncedTwice);

            filePaths.Add(path);
        }

        return filePaths;
    }

    // Like the uploaded files' paths, and each one is spelled as the mod has it when the mod has it already, so its new content takes the place of the old.
    private List<string> CheckUploadedUnusedFilePaths(IEnumerable<string> announcedPaths, Mod mod)
    {
        List<string> filePaths = [];

        foreach (string announcedPath in announcedPaths)
        {
            string path;
            try
            {
                path = _modDirectoryLayout.NormalizeUnusedFilePath(announcedPath);
            }
            catch (InvalidDataException exception)
            {
                throw new ModEditException(ModEditRefusal.InvalidPath, exception);
            }

            if (filePaths.Contains(path, StringComparer.OrdinalIgnoreCase))
                throw new ModEditException(ModEditRefusal.AnnouncedTwice);

            ModUnusedFile? existingFile = mod.UnusedFiles.FirstOrDefault(file => string.Equals(file.Path, path, StringComparison.OrdinalIgnoreCase));
            filePaths.Add(existingFile?.Path ?? path);
        }

        return filePaths;
    }

    // Each kept path must be one of the mod's files, once; it is spelled as the mod has it.
    private static List<string> FindKeptFilePaths(Mod mod, IEnumerable<string> keptPaths)
    {
        List<string> filePaths = [];

        foreach (string keptPath in keptPaths)
        {
            ModFile file = mod.Files.FirstOrDefault(modFile => string.Equals(modFile.TargetPath, keptPath, StringComparison.OrdinalIgnoreCase))
                ?? throw new ModEditException(ModEditRefusal.NotInMod);

            if (filePaths.Contains(file.TargetPath))
                throw new ModEditException(ModEditRefusal.AnnouncedTwice);

            filePaths.Add(file.TargetPath);
        }

        return filePaths;
    }

    // Each removed path must be one of the mod's unused files, once; it is spelled as the mod has it.
    private static List<string> FindRemovedUnusedFilePaths(Mod mod, IEnumerable<string> removedPaths)
    {
        List<string> filePaths = [];

        foreach (string removedPath in removedPaths)
        {
            ModUnusedFile file = mod.UnusedFiles.FirstOrDefault(unusedFile => string.Equals(unusedFile.Path, removedPath, StringComparison.OrdinalIgnoreCase))
                ?? throw new ModEditException(ModEditRefusal.NotInMod);

            if (filePaths.Contains(file.Path))
                throw new ModEditException(ModEditRefusal.AnnouncedTwice);

            filePaths.Add(file.Path);
        }

        return filePaths;
    }

    // The mod's files that are neither kept nor uploaded again.
    private static List<string> FindRemovedFilePaths(Mod mod, List<string> keptFilePaths, List<string> uploadedFilePaths)
    {
        IEnumerable<string> query =
            from file in mod.Files
            where !keptFilePaths.Contains(file.TargetPath, StringComparer.OrdinalIgnoreCase)
            where !uploadedFilePaths.Contains(file.TargetPath, StringComparer.OrdinalIgnoreCase)
            select file.TargetPath;

        return query.ToList();
    }

    private static void CheckEverythingArrived(ModEdit edit)
    {
        IEnumerable<string> query =
            from path in edit.Start.UploadedFilePaths
            where edit.FindReceivedFile(path) is null
            select path;

        IEnumerable<string> unusedFileQuery =
            from path in edit.Start.UploadedUnusedFilePaths
            where edit.FindReceivedUnusedFile(path) is null
            select path;

        List<string> missing = query
            .Concat(unusedFileQuery)
            .ToList();

        if (edit.Start.PreviewChange == ModPreviewChange.Replace && !edit.IsPreviewReceived)
            missing.Add(ModDirectoryNames.PreviewFileName);

        if (edit.Start.CardImageChange == ModPreviewChange.Replace && !edit.IsCardImageReceived)
            missing.Add(ModDirectoryNames.CardImageFileName);

        if (missing.Count > 0)
            throw new ModEditException(ModEditRefusal.Incomplete, missing);
    }

    // The mod as the edit leaves it: kept files as they were, uploaded files with their new content (as new files, so nothing still holds on to the old content), and
    //  the revision raised.
    private static Mod CreateEditedMod(Mod mod, ModEdit edit)
    {
        IEnumerable<ModFile> keptFiles =
            from file in mod.Files
            where edit.KeptFilePaths.Contains(file.TargetPath)
            select file;

        IEnumerable<ModFile> uploadedFiles =
            from path in edit.Start.UploadedFilePaths
            let received = edit.FindReceivedFile(path)!
            select new ModFile { Id = Guid.NewGuid(), ModId = mod.Id, TargetPath = path, ContentHash = received.ContentHash, ContentLength = received.ContentLength };

        List<ModFile> files = keptFiles
            .Concat(uploadedFiles)
            .ToList();

        IEnumerable<ModUnusedFile> keptUnusedFiles =
            from file in mod.UnusedFiles
            where !edit.RemovedUnusedFilePaths.Contains(file.Path)
            where !edit.Start.UploadedUnusedFilePaths.Contains(file.Path)
            select file;

        IEnumerable<ModUnusedFile> uploadedUnusedFiles =
            from path in edit.Start.UploadedUnusedFilePaths
            let received = edit.FindReceivedUnusedFile(path)!
            select new ModUnusedFile { Id = Guid.NewGuid(), ModId = mod.Id, Path = path, ContentHash = received.ContentHash, ContentLength = received.ContentLength };

        List<ModUnusedFile> unusedFiles = keptUnusedFiles
            .Concat(uploadedUnusedFiles)
            .ToList();

        Mod editedMod = new Mod
        {
            Id = mod.Id,
            ImportedAt = mod.ImportedAt,
            HasPreviewImage = edit.Start.PreviewChange switch
            {
                ModPreviewChange.Replace => true,
                ModPreviewChange.Remove => false,
                _ => mod.HasPreviewImage
            },
            HasCardImage = edit.Start.CardImageChange switch
            {
                ModPreviewChange.Replace => true,
                ModPreviewChange.Remove => false,
                _ => mod.HasCardImage
            },
            PreviewPlacement = edit.Start.PreviewPlacement.Copy(),
            LastChangedAt = DateTime.UtcNow,
            Revision = mod.Revision + 1,
            Files = files,
            UnusedFiles = unusedFiles
        };
        editedMod.CopyDetailsFrom(edit.Start);

        return editedMod;
    }

    private static void RefuseWhenCommitting(ModEdit edit)
    {
        if (edit.Activity.IsClaimed)
            throw new ModEditException(ModEditRefusal.Busy);
    }
}
