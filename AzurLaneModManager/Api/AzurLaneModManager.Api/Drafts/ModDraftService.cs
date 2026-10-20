using System.Collections.Concurrent;
using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Data;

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
    private readonly ConcurrentDictionary<Guid, ModDraftActivity> _activities = [];

    public ModDraftService(ModCatalogStore modCatalogStore, ModDraftStore modDraftStore, ModLibraryStorage modLibraryStorage)
    {
        _modCatalogStore = modCatalogStore;
        _modDraftStore = modDraftStore;
        _modLibraryStorage = modLibraryStorage;
    }

    /// <summary>
    /// Check the metadata and open a draft for it with <paramref name="modId"/>, the id the mod will get. The client
    /// chooses the id, so it knows the draft also when the answer to its start never arrived, and can send the start again:
    /// a draft with this id and name is that start's, and stays as it is. Returns whether the draft was opened now.
    /// </summary>
    /// <exception cref="ModDraftException">
    /// The id is empty, or the metadata misses a name, a category or files, names a file that is not a game path,
    /// announces a card image without a preview, or places the preview outside its limits (400); the id is another
    /// draft's or a mod's, or the name is taken by a mod or another draft (409).
    /// </exception>
    public async Task<bool> StartAsync(Guid modId, ModDraftStart start, CancellationToken cancellationToken = default)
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
            throw new ModDraftException(StatusCodes.Status400BadRequest, "A card image is made from the preview, so it needs one.");

        // A start sent without a placement gets the middle, as a new mod has.
        ModPreviewPlacement placement = start.PreviewPlacement ?? new ModPreviewPlacement();
        if (!placement.IsWithinLimits())
            throw new ModDraftException(StatusCodes.Status400BadRequest, "The preview's placement is outside its limits.");

        List<string> filePaths = CheckFilePaths(start.FilePaths);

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
            CharacterOrShip = start.CharacterOrShip,
            Tags = start.Tags.ToList(),
            ImportedAt = now,
            ExpectsPreview = start.HasPreviewImage,
            ExpectsCardImage = start.HasCardImage,
            PreviewPlacement = placement.Copy(),
            LastActivityUtc = now,
            Files = filePaths.Select(path => new ModDraftFile { Id = Guid.NewGuid(), TargetPath = path }).ToList()
        };

        await _modDraftStore.AddDraftAsync(draft, cancellationToken);

        return true;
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
        ModDraft draft = await GetDraftAsync(modId, cancellationToken);
        string announcedPath = draft.Files.Select(file => file.TargetPath).FirstOrDefault(path => string.Equals(path, targetPath, StringComparison.OrdinalIgnoreCase))
            ?? throw new ModDraftException(StatusCodes.Status400BadRequest, $"'{targetPath}' is not one of the files this draft announced.");

        ModDraftActivity activity = GetActivity(modId);
        activity.EnterRequest();
        try
        {
            RefuseWhenCommitting(activity);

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
    /// Store the preview image, when the draft announced one.
    /// </summary>
    public async Task SavePreviewAsync(Guid modId, Stream content, CancellationToken cancellationToken = default)
    {
        ModDraft draft = await GetDraftAsync(modId, cancellationToken);

        if (!draft.ExpectsPreview)
            throw new ModDraftException(StatusCodes.Status400BadRequest, "This draft did not announce a preview image.");

        ModDraftActivity activity = GetActivity(modId);
        activity.EnterRequest();
        try
        {
            RefuseWhenCommitting(activity);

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
    /// or it is being committed (409).
    /// </exception>
    public async Task SaveCardImageAsync(Guid modId, Stream content, CancellationToken cancellationToken = default)
    {
        ModDraft draft = await GetDraftAsync(modId, cancellationToken);

        if (!draft.ExpectsCardImage)
            throw new ModDraftException(StatusCodes.Status400BadRequest, "This draft did not announce a card image.");

        ModDraftActivity activity = GetActivity(modId);
        activity.EnterRequest();
        try
        {
            RefuseWhenCommitting(activity);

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
        ModDraft draft = await GetDraftAsync(modId, cancellationToken);
        ModDraftActivity activity = GetActivity(modId);

        if (activity.IsBusy)
            throw new ModDraftException(StatusCodes.Status409Conflict, "A file of this draft is still being received.");

        if (!activity.TryStartCommit())
            throw new ModDraftException(StatusCodes.Status409Conflict, "This draft is already being committed.");

        try
        {
            CheckEverythingArrived(draft);

            if (await _modCatalogStore.ModNameExistsAsync(draft.Name, cancellationToken))
                throw new ModDraftException(StatusCodes.Status409Conflict, $"A mod named '{draft.Name}' was added in the meantime.");

            Mod mod = CreateMod(draft);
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

        if (activity.IsBusy || activity.IsCommitting)
            throw new ModDraftException(StatusCodes.Status409Conflict, "This draft is being received or committed right now.");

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
            ?? throw new ModDraftException(StatusCodes.Status404NotFound, "There is no such draft (it may have been committed or cancelled).");

    private ModDraftActivity GetActivity(Guid modId) =>
        _activities.GetOrAdd(modId, _ => new ModDraftActivity());

    // The mod the draft becomes: the same metadata under the same id, with the files that arrived.
    private static Mod CreateMod(ModDraft draft)
    {
        DateTime now = DateTime.UtcNow;

        return new Mod
        {
            Id = draft.Id,
            Name = draft.Name,
            Description = draft.Description,
            Authors = draft.Authors.ToList(),
            Source = draft.Source,
            Category = draft.Category,
            SubCategory = draft.SubCategory,
            CharacterOrShip = draft.CharacterOrShip,
            Tags = draft.Tags.ToList(),
            ImportedAt = draft.ImportedAt,
            HasPreviewImage = draft.PreviewReceived,
            HasCardImage = draft.CardImageReceived,
            PreviewPlacement = draft.PreviewPlacement.Copy(),
            LastChangedAt = now,
            Revision = 1,
            Files = draft.Files
                .Select(file => new ModFile { Id = Guid.NewGuid(), ModId = draft.Id, TargetPath = file.TargetPath, ContentHash = file.ContentHash!, ContentLength = file.ContentLength!.Value })
                .ToList()
        };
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

        List<string> missing = query.ToList();

        if (draft.ExpectsPreview && !draft.PreviewReceived)
            missing.Add("the preview image");

        if (draft.ExpectsCardImage && !draft.CardImageReceived)
            missing.Add("the card image");

        if (missing.Count > 0)
            throw new ModDraftException(StatusCodes.Status409Conflict, $"The draft is not complete, still missing: {string.Join(", ", missing)}.");
    }

    private static void RefuseWhenCommitting(ModDraftActivity activity)
    {
        if (activity.IsCommitting)
            throw new ModDraftException(StatusCodes.Status409Conflict, "This draft is being committed.");
    }
}
