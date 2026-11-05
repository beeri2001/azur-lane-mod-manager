using System.Collections.Concurrent;
using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Data;
using AzurLaneModManager.Mods.Drafts;
using AzurLaneModManager.Mods.Edits;
using AzurLaneModManager.Mods.Previews;

namespace AzurLaneModManager.Api.Drafts;

/// <summary>
/// Receives a mod from a client in steps: start a draft (the metadata and the files to expect), one request per file (and one
/// each for the preview and the card image), then commit. The draft is kept in the catalog database, in its own tables, so
/// it survives a restart of the Api and waits until its client commits or cancels it: drafts never expire. The files go
/// straight into the mod's directory in the library, and the mod only exists in the catalog once the draft is committed.
/// </summary>
public sealed class ModDraftService
{
    private readonly ModCatalogStore _modCatalogStore;
    private readonly ModDraftStore _modDraftStore;
    private readonly ModLibraryStorage _modLibraryStorage;
    private readonly ILogger<ModDraftService> _logger;
    private readonly ConcurrentDictionary<Guid, ModDraftActivity> _activities = [];

    public ModDraftService(ModCatalogStore modCatalogStore, ModDraftStore modDraftStore, ModLibraryStorage modLibraryStorage, ILogger<ModDraftService> logger)
    {
        _modCatalogStore = modCatalogStore;
        _modDraftStore = modDraftStore;
        _modLibraryStorage = modLibraryStorage;
        _logger = logger;
    }

    /// <summary>
    /// Check the metadata and open a draft for it with <paramref name="modId"/>, the id the mod will get. The client
    /// chooses the id, so it knows the draft also when the answer to its start never arrived, and can send the start again:
    /// a draft with this id and name is that start's, and stays as it is. Returns whether the draft was opened now.
    /// </summary>
    /// <exception cref="ModDraftException">
    /// The id is empty, or the metadata misses a name, a category or files, names a file that is not a game path or an
    /// unused file whose path would leave its directory, announces a card image without a preview, or places the preview
    /// outside its limits (400); the id is another draft's or a mod's, or the name is taken by a mod or another draft (409).
    /// </exception>
    public async Task<bool> StartAsync(Guid modId, ModDraftStart start, CancellationToken cancellationToken = default)
    {
        (string name, ModPreviewPlacement placement, List<string> filePaths, List<string> unusedFilePaths) = CheckStart(modId, start);

        ModDraft? existingDraft = await _modDraftStore.GetDraftAsync(modId, cancellationToken);
        if (existingDraft is not null)
        {
            if (existingDraft.Name == name)
                return false;

            throw new ModDraftException(StatusCodes.Status409Conflict, "Another draft has this id.");
        }

        if (await _modCatalogStore.GetModAsync(modId, cancellationToken) is not null)
            throw new ModDraftException(StatusCodes.Status409Conflict, "A mod has this id already.");

        if (await _modCatalogStore.ModNameExistsAsync(name, cancellationToken) || await _modDraftStore.DraftNameExistsAsync(name, cancellationToken))
            throw new ModDraftException(StatusCodes.Status409Conflict, $"A mod named '{name}' already exists, or is being drafted.");

        DateTime now = DateTime.UtcNow;
        ModDraft draft = new()
        {
            Id = modId,
            Name = name,
            Description = start.Description,
            Authors = start.Authors.ToList(),
            Source = start.Source,
            Category = start.Category.Trim(),
            SubCategory = start.SubCategory,
            ShipIds = start.ShipIds.Distinct().ToList(),
            Tags = start.Tags.ToList(),
            ImportedAt = now,
            ExpectsPreview = start.HasPreviewImage,
            ExpectsCardImage = start.HasCardImage,
            PreviewPlacement = placement.Copy(),
            LastActivityUtc = now,
            Files = CreateDraftFiles(filePaths),
            UnusedFiles = CreateDraftUnusedFiles(unusedFilePaths)
        };

        await _modDraftStore.AddDraftAsync(draft, cancellationToken);

        return true;
    }

    /// <summary>
    /// Change a draft's details to <paramref name="start"/>, checked as a start is, so a client that changed the mod since
    /// its draft started can go on with it. The files and unused files still announced keep what arrived for them, a
    /// newly announced one is missing until it is sent, and one no longer announced goes with what arrived for it; so do
    /// a preview and a card image no longer announced. A new name renames the draft's directory in the library.
    /// </summary>
    /// <exception cref="ModDraftException">
    /// The details miss a name, a category or files, name a file that is not a game path or an unused file whose path
    /// would leave its directory, announce a card image without a preview, or place the preview outside its limits
    /// (400); there is no such draft (404); the new name is a mod's or another draft's, or another directory has it
    /// already, a file is being received, the draft is being committed or changed, or what it no longer announces could
    /// not be deleted (409).
    /// </exception>
    public async Task UpdateAsync(Guid modId, ModDraftStart start, CancellationToken cancellationToken = default)
    {
        (string name, ModPreviewPlacement placement, List<string> filePaths, List<string> unusedFilePaths) = CheckStart(modId, start);
        await GetDraftAsync(modId, cancellationToken);
        ModDraftActivity activity = ClaimForDetailsChange(modId);

        try
        {
            // Read under the claim: a commit or another change may have finished since the draft was found.
            ModDraft draft = await GetDraftAsync(modId, cancellationToken);

            if (!string.Equals(draft.Name, name, StringComparison.Ordinal))
                await CheckNewNameAsync(draft, name, cancellationToken);

            // Also what has not fully arrived: a transfer that failed leaves part of its file behind.
            IEnumerable<string> removedPathQuery =
                from file in draft.Files
                where !filePaths.Contains(file.TargetPath, StringComparer.OrdinalIgnoreCase)
                select file.TargetPath;

            IEnumerable<string> removedUnusedPathQuery =
                from file in draft.UnusedFiles
                where !unusedFilePaths.Contains(file.Path, StringComparer.OrdinalIgnoreCase)
                select file.Path;

            List<string> removedPaths = removedPathQuery.ToList();
            List<string> removedUnusedPaths = removedUnusedPathQuery.ToList();
            ModPreviewChange previewChange = start.HasPreviewImage ? ModPreviewChange.Keep : ModPreviewChange.Remove;
            ModPreviewChange cardImageChange = start.HasCardImage ? ModPreviewChange.Keep : ModPreviewChange.Remove;

            AppliedModEdit appliedChange;
            try
            {
                appliedChange = _modLibraryStorage.ChangeDraft(draft, name, removedPaths, removedUnusedPaths, previewChange, cardImageChange);
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                throw new ModDraftException(StatusCodes.Status409Conflict, $"Could not change what this draft received: {exception.Message}");
            }

            ModDraft changedDraft = new()
            {
                Id = modId,
                Name = name,
                Description = start.Description,
                Authors = start.Authors.ToList(),
                Source = start.Source,
                Category = start.Category.Trim(),
                SubCategory = start.SubCategory,
                ShipIds = start.ShipIds.Distinct().ToList(),
                Tags = start.Tags.ToList(),
                ExpectsPreview = start.HasPreviewImage,
                ExpectsCardImage = start.HasCardImage,
                PreviewPlacement = placement.Copy(),
                Files = CreateDraftFiles(filePaths),
                UnusedFiles = CreateDraftUnusedFiles(unusedFilePaths)
            };

            try
            {
                if (!await _modDraftStore.ChangeDraftAsync(changedDraft, cancellationToken))
                    throw DraftGone();
            }
            catch
            {
                _modLibraryStorage.RevertEdit(appliedChange);

                throw;
            }

            FinishFiles(appliedChange);
        }
        finally
        {
            activity.EndDetailsChange();
        }
    }

    /// <summary>
    /// The drafts with what has arrived, the one that was active last first.
    /// </summary>
    public Task<IReadOnlyList<ModDraft>> GetDraftsAsync(CancellationToken cancellationToken = default) =>
        _modDraftStore.GetDraftsAsync(cancellationToken);

    /// <summary>
    /// Store one of the announced files, hashing it while it is written. Sending a file again replaces it.
    /// </summary>
    public async Task<ModDraftFile> SaveFileAsync(Guid modId, string targetPath, Stream content, CancellationToken cancellationToken = default)
    {
        ModDraftActivity activity = await EnterRequestAsync(modId, cancellationToken);
        try
        {
            ModDraft draft = await GetDraftAsync(modId, cancellationToken);
            IEnumerable<string> query =
                from file in draft.Files
                where string.Equals(file.TargetPath, targetPath, StringComparison.OrdinalIgnoreCase)
                select file.TargetPath;

            string announcedPath = query.FirstOrDefault()
                ?? throw new ModDraftException(StatusCodes.Status400BadRequest, $"'{targetPath}' is not one of the files this draft announced.");

            (string hash, long length) = await _modLibraryStorage.SaveFileAsync(draft, announcedPath, content, cancellationToken);

            return await _modDraftStore.SaveDraftFileAsync(modId, announcedPath, hash, length, cancellationToken)
                ?? throw new ModDraftException(StatusCodes.Status404NotFound, "The draft is gone (it was committed or cancelled while the file was received).");
        }
        finally
        {
            activity.LeaveRequest();
        }
    }

    /// <summary>
    /// Store one of the announced unused files, hashing it while it is written. Sending a file again replaces it.
    /// </summary>
    /// <exception cref="ModDraftException">
    /// There is no such draft (404), the draft did not announce the file (400), or it is being committed or changed (409).
    /// </exception>
    public async Task<ModDraftUnusedFile> SaveUnusedFileAsync(Guid modId, string path, Stream content, CancellationToken cancellationToken = default)
    {
        ModDraftActivity activity = await EnterRequestAsync(modId, cancellationToken);
        try
        {
            ModDraft draft = await GetDraftAsync(modId, cancellationToken);
            ModDraftUnusedFile announcedFile = draft.UnusedFiles.FirstOrDefault(file => string.Equals(file.Path, path, StringComparison.OrdinalIgnoreCase))
                ?? throw new ModDraftException(StatusCodes.Status400BadRequest, $"'{path}' is not one of the unused files this draft announced.");
            string announcedPath = announcedFile.Path;

            (string hash, long length) = await _modLibraryStorage.SaveUnusedFileAsync(draft, announcedPath, content, cancellationToken);

            return await _modDraftStore.SaveDraftUnusedFileAsync(modId, announcedPath, hash, length, cancellationToken)
                ?? throw DraftGone();
        }
        finally
        {
            activity.LeaveRequest();
        }
    }

    /// <summary>
    /// Store the preview image, when the draft announced one.
    /// </summary>
    public async Task SavePreviewAsync(Guid modId, Stream content, CancellationToken cancellationToken = default)
    {
        ModDraftActivity activity = await EnterRequestAsync(modId, cancellationToken);
        try
        {
            ModDraft draft = await GetDraftAsync(modId, cancellationToken);
            if (!draft.ExpectsPreview)
                throw new ModDraftException(StatusCodes.Status400BadRequest, "This draft did not announce a preview image.");

            await _modLibraryStorage.SavePreviewAsync(draft, content, cancellationToken);
            await _modDraftStore.MarkDraftPreviewReceivedAsync(modId, cancellationToken);
        }
        catch (InvalidDataException exception)
        {
            throw new ModDraftException(StatusCodes.Status400BadRequest, exception.Message);
        }
        finally
        {
            activity.LeaveRequest();
        }
    }

    /// <summary>
    /// Store the card image, when the draft announced one.
    /// </summary>
    /// <exception cref="ModDraftException">
    /// There is no such draft (404), the draft did not announce a card image or the image is not a PNG or a JPEG (400),
    /// or it is being committed or changed (409).
    /// </exception>
    public async Task SaveCardImageAsync(Guid modId, Stream content, CancellationToken cancellationToken = default)
    {
        ModDraftActivity activity = await EnterRequestAsync(modId, cancellationToken);
        try
        {
            ModDraft draft = await GetDraftAsync(modId, cancellationToken);
            if (!draft.ExpectsCardImage)
                throw new ModDraftException(StatusCodes.Status400BadRequest, "This draft did not announce a card image.");

            await _modLibraryStorage.SaveCardImageAsync(draft, content, cancellationToken);
            await _modDraftStore.MarkDraftCardImageReceivedAsync(modId, cancellationToken);
        }
        catch (InvalidDataException exception)
        {
            throw new ModDraftException(StatusCodes.Status400BadRequest, exception.Message);
        }
        finally
        {
            activity.LeaveRequest();
        }
    }

    /// <summary>
    /// Finish the draft: every announced file (and the preview and the card image) must have arrived, and the mod is
    /// added to the catalog.
    /// </summary>
    public async Task<Mod> CommitAsync(Guid modId, CancellationToken cancellationToken = default)
    {
        await GetDraftAsync(modId, cancellationToken);
        ModDraftActivity activity = GetActivity(modId);

        if (!activity.TryStartCommit())
            throw new ModDraftException(StatusCodes.Status409Conflict, "This draft is being committed or changed.");

        try
        {
            if (activity.IsBusy)
                throw new ModDraftException(StatusCodes.Status409Conflict, "A file of this draft is still being received.");

            // Read under the claim: a change of the draft's details may have finished since it was found.
            ModDraft draft = await GetDraftAsync(modId, cancellationToken);
            CheckEverythingArrived(draft);

            if (await _modCatalogStore.ModNameExistsAsync(draft.Name, cancellationToken))
                throw new ModDraftException(StatusCodes.Status409Conflict, $"A mod named '{draft.Name}' was added in the meantime.");

            Mod mod = CreateMod(draft);
            CheckEverythingStored(mod);
            await _modDraftStore.CommitDraftAsync(mod, cancellationToken);
            _activities.TryRemove(modId, out _);

            return mod;
        }
        catch
        {
            activity.FailCommit();

            throw;
        }
    }

    /// <summary>
    /// Give a draft up: it is forgotten and what it received is deleted.
    /// </summary>
    public async Task CancelAsync(Guid modId, CancellationToken cancellationToken = default)
    {
        ModDraft draft = await GetDraftAsync(modId, cancellationToken);
        ModDraftActivity activity = GetActivity(modId);

        if (activity.IsBusy || activity.IsClaimed)
            throw new ModDraftException(StatusCodes.Status409Conflict, "This draft is being received, changed or committed right now.");

        try
        {
            _modLibraryStorage.DeleteMod(draft);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new ModDraftException(StatusCodes.Status409Conflict, $"Could not delete what this draft received: {exception.Message}");
        }

        await _modDraftStore.RemoveDraftAsync(modId, cancellationToken);
        _activities.TryRemove(modId, out _);
    }

    private async Task<ModDraft> GetDraftAsync(Guid modId, CancellationToken cancellationToken) =>
        await _modDraftStore.GetDraftAsync(modId, cancellationToken)
            ?? throw DraftGone();

    private static ModDraftException DraftGone() =>
        new ModDraftException(StatusCodes.Status404NotFound, "There is no such draft (it may have been committed or cancelled).");

    // The draft store has the change already, so it stands; what could not be deleted is in the draft's edit directory,
    // which the mod's first edit deletes before it starts.
    private void FinishFiles(AppliedModEdit appliedChange)
    {
        try
        {
            _modLibraryStorage.FinishEdit(appliedChange);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "A draft's details were changed, but what the change left in its directory could not be deleted.");
        }
    }

    // Callers find the draft first, so an unknown id never gets an activity.
    private ModDraftActivity GetActivity(Guid modId) =>
        _activities.GetOrAdd(modId, _ => new ModDraftActivity());

    // A file arriving counts as a request of its draft before it checks the claim, and a commit or a change claims before
    // it checks for requests, so one of the two always sees the other.
    private async Task<ModDraftActivity> EnterRequestAsync(Guid modId, CancellationToken cancellationToken)
    {
        await GetDraftAsync(modId, cancellationToken);
        ModDraftActivity activity = GetActivity(modId);

        activity.EnterRequest();
        if (activity.IsClaimed)
        {
            activity.LeaveRequest();

            throw new ModDraftException(StatusCodes.Status409Conflict, "This draft is being committed or changed.");
        }

        return activity;
    }

    private ModDraftActivity ClaimForDetailsChange(Guid modId)
    {
        ModDraftActivity activity = GetActivity(modId);

        if (!activity.TryStartDetailsChange())
            throw new ModDraftException(StatusCodes.Status409Conflict, "This draft is being committed or changed.");

        if (activity.IsBusy)
        {
            activity.EndDetailsChange();

            throw new ModDraftException(StatusCodes.Status409Conflict, "A file of this draft is still being received.");
        }

        return activity;
    }

    private static List<ModDraftFile> CreateDraftFiles(List<string> filePaths)
    {
        IEnumerable<ModDraftFile> query =
            from path in filePaths
            select new ModDraftFile { Id = Guid.NewGuid(), TargetPath = path };

        return query.ToList();
    }

    private static List<ModDraftUnusedFile> CreateDraftUnusedFiles(List<string> unusedFilePaths)
    {
        IEnumerable<ModDraftUnusedFile> query =
            from path in unusedFilePaths
            select new ModDraftUnusedFile { Id = Guid.NewGuid(), Path = path };

        return query.ToList();
    }

    // The mod the draft becomes: the same metadata under the same id, with the files and unused files that arrived.
    private static Mod CreateMod(ModDraft draft)
    {
        DateTime now = DateTime.UtcNow;

        IEnumerable<ModFile> fileQuery =
            from file in draft.Files
            select new ModFile { Id = Guid.NewGuid(), ModId = draft.Id, TargetPath = file.TargetPath, ContentHash = file.ContentHash!, ContentLength = file.ContentLength!.Value };

        IEnumerable<ModUnusedFile> unusedFileQuery =
            from file in draft.UnusedFiles
            select new ModUnusedFile { Id = Guid.NewGuid(), ModId = draft.Id, Path = file.Path, ContentHash = file.ContentHash!, ContentLength = file.ContentLength!.Value };

        List<ModFile> files = fileQuery.ToList();
        List<ModUnusedFile> unusedFiles = unusedFileQuery.ToList();

        return new Mod
        {
            Id = draft.Id,
            Name = draft.Name,
            Description = draft.Description,
            Authors = draft.Authors.ToList(),
            Source = draft.Source,
            Category = draft.Category,
            SubCategory = draft.SubCategory,
            ShipIds = draft.ShipIds.ToList(),
            Tags = draft.Tags.ToList(),
            ImportedAt = draft.ImportedAt,
            HasPreviewImage = draft.PreviewReceived,
            HasCardImage = draft.CardImageReceived,
            PreviewPlacement = draft.PreviewPlacement.Copy(),
            LastChangedAt = now,
            Revision = 1,
            Files = files,
            UnusedFiles = unusedFiles
        };
    }

    // A draft that changes its name keeps its id; the name must still be its own (a mod's or another draft's is taken),
    // and its directory must be free to take it.
    private async Task CheckNewNameAsync(ModDraft draft, string name, CancellationToken cancellationToken)
    {
        if (await _modCatalogStore.ModNameExistsAsync(name, cancellationToken) || await _modDraftStore.OtherDraftNameExistsAsync(draft.Id, name, cancellationToken))
            throw new ModDraftException(StatusCodes.Status409Conflict, $"A mod named '{name}' already exists, or is being drafted.");

        if (_modLibraryStorage.IsRenameBlocked(draft, name))
            throw new ModDraftException(StatusCodes.Status409Conflict, $"The library has a directory for the name '{name}' already; delete the leftover directories first.");
    }

    // What a start (or a change of a draft's details) must hold before anything is stored: its trimmed name, its
    // placement (the middle when none was sent, as a new mod has), its checked game paths and its unused files' checked
    // paths.
    private static (string Name, ModPreviewPlacement Placement, List<string> FilePaths, List<string> UnusedFilePaths) CheckStart(Guid modId, ModDraftStart start)
    {
        if (modId == Guid.Empty)
            throw new ModDraftException(StatusCodes.Status400BadRequest, "The mod needs an id.");

        string name = start.Name.Trim();
        if (name.Length == 0)
            throw new ModDraftException(StatusCodes.Status400BadRequest, "The mod needs a name.");

        if (string.IsNullOrWhiteSpace(start.Category))
            throw new ModDraftException(StatusCodes.Status400BadRequest, "The mod needs a category.");

        if (start.FilePaths.Count == 0)
            throw new ModDraftException(StatusCodes.Status400BadRequest, "A mod needs at least one file.");

        if (start.HasCardImage && !start.HasPreviewImage)
            throw new ModDraftException(StatusCodes.Status400BadRequest, "A card image is created from the preview, so it needs one.");

        ModPreviewPlacement placement = start.PreviewPlacement ?? new ModPreviewPlacement();
        if (!placement.IsWithinLimits())
            throw new ModDraftException(StatusCodes.Status400BadRequest, "The preview's placement is outside its limits.");

        return (name, placement, CheckFilePaths(start.FilePaths), CheckUnusedFilePaths(start.UnusedFilePaths));
    }

    // An unused file's path is kept with / between its directories; one that would leave the directory, or that is
    // announced twice, is refused before anything is stored.
    private static List<string> CheckUnusedFilePaths(IEnumerable<string> announcedPaths)
    {
        List<string> unusedFilePaths = [];

        foreach (string announcedPath in announcedPaths)
        {
            string path;
            try
            {
                path = ModDirectoryLayout.NormalizeUnusedFilePath(announcedPath);
            }
            catch (InvalidDataException exception)
            {
                throw new ModDraftException(StatusCodes.Status400BadRequest, $"'{announcedPath}' is not a valid path for an unused file: {exception.Message}");
            }

            if (unusedFilePaths.Contains(path, StringComparer.OrdinalIgnoreCase))
                throw new ModDraftException(StatusCodes.Status400BadRequest, $"The unused file '{path}' is announced twice.");

            unusedFilePaths.Add(path);
        }

        return unusedFilePaths;
    }

    // A path that would leave the mod's directory, or that is announced twice, is refused before anything is stored.
    private static List<string> CheckFilePaths(IEnumerable<string> announcedPaths)
    {
        List<string> filePaths = [];

        foreach (string path in announcedPaths)
        {
            try
            {
                ModDirectoryLayout.GetRelativeFilePath(path);
            }
            catch (InvalidDataException exception)
            {
                throw new ModDraftException(StatusCodes.Status400BadRequest, $"'{path}' is not a valid game path: {exception.Message}");
            }

            if (filePaths.Contains(path, StringComparer.OrdinalIgnoreCase))
                throw new ModDraftException(StatusCodes.Status400BadRequest, $"'{path}' is announced twice.");

            filePaths.Add(path);
        }

        return filePaths;
    }

    private static void CheckEverythingArrived(ModDraft draft)
    {
        IEnumerable<string> query =
            from file in draft.Files
            where !file.IsReceived
            select file.TargetPath;

        IEnumerable<string> unusedQuery =
            from file in draft.UnusedFiles
            where !file.IsReceived
            select file.Path;

        List<string> missing = query.Concat(unusedQuery).ToList();

        if (draft.ExpectsPreview && !draft.PreviewReceived)
            missing.Add("the preview image");

        if (draft.ExpectsCardImage && !draft.CardImageReceived)
            missing.Add("the card image");

        if (missing.Count > 0)
            throw new ModDraftException(StatusCodes.Status409Conflict, $"The draft is not complete, still missing: {string.Join(", ", missing)}.");
    }

    // The database says what arrived; a change of the draft's details that failed halfway may have deleted some of it
    // from the library already. The client sends the change again, which finishes it.
    private void CheckEverythingStored(Mod mod)
    {
        IEnumerable<string> query =
            from file in mod.Files
            where _modLibraryStorage.FindFile(mod, file) is null
            select file.TargetPath;

        IEnumerable<string> unusedQuery =
            from file in mod.UnusedFiles
            where _modLibraryStorage.FindUnusedFile(mod, file) is null
            select file.Path;

        List<string> missing = query.Concat(unusedQuery).ToList();

        if (mod.HasPreviewImage && _modLibraryStorage.FindPreview(mod) is null)
            missing.Add("the preview image");

        if (mod.HasCardImage && _modLibraryStorage.FindCardImage(mod) is null)
            missing.Add("the card image");

        if (missing.Count > 0)
            throw new ModDraftException(StatusCodes.Status409Conflict, $"The library misses what arrived for: {string.Join(", ", missing)}.");
    }
}
