using AzurLaneModManager.Mods.Files;
using AzurLaneModManager.Mods.Groups;
using AzurLaneModManager.Mods.Install;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace AzurLaneModManager.Mods.Data;

/// <summary>
/// Reads and writes the mod catalog.
/// The database is created on first use (see <see cref="ModCatalogDatabase"/>).
/// The drafts have their own store, <see cref="ModDraftStore"/>.
/// Not sealed, so the tests can derive a spy from it with the lookups only they need.
/// </summary>
public class ModCatalogStore
{
    private readonly ModCatalogDatabase _database;

    public ModCatalogStore(ModCatalogDatabase database)
    {
        _database = database;
    }

    /// <summary>
    /// All mods with their files, unused files and install state, ordered by name, ignoring letter case.
    /// </summary>
    public async Task<IReadOnlyList<Mod>> GetModsAsync(CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenForReadingAsync(cancellationToken);

        IQueryable<Mod> query =
            from mod in database.Mods
                .Include(entity => entity.Files)
                .Include(entity => entity.UnusedFiles)
                .Include(entity => entity.InstallState!)
                    .ThenInclude(state => state.Files)
                .AsNoTracking()
            select mod;

        List<Mod> mods = await query.ToListAsync(cancellationToken);

        // Ordered here, not by SQLite: its own case-insensitive order knows only the letters A to Z.
        mods.Sort((first, second) => StringComparer.InvariantCultureIgnoreCase.Compare(first.Name, second.Name));
        return mods;
    }

    /// <summary>
    /// One mod with its files, unused files and install state, or null when there is no mod with that id.
    /// </summary>
    public async Task<Mod?> GetModAsync(Guid modId, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenForReadingAsync(cancellationToken);

        IQueryable<Mod> query =
            from mod in database.Mods
                .Include(entity => entity.Files)
                .Include(entity => entity.UnusedFiles)
                .Include(entity => entity.InstallState!)
                    .ThenInclude(state => state.Files)
                .AsNoTracking()
            where mod.Id == modId
            select mod;

        return await query.FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>
    /// One mod with its files and unused files, or null when there is no mod with that name.
    /// </summary>
    public async Task<Mod?> FindModByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenForReadingAsync(cancellationToken);

        IQueryable<Mod> query =
            from mod in database.Mods
                .Include(entity => entity.Files)
                .Include(entity => entity.UnusedFiles)
                .AsNoTracking()
            where mod.Name == name
            select mod;

        return await query.FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool> ModNameExistsAsync(string name, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenAsync(cancellationToken);

        IQueryable<Mod> query =
            from mod in database.Mods
            where mod.Name == name
            select mod;

        return await query.AnyAsync(cancellationToken);
    }

    /// <summary>
    /// Add a mod.
    /// Its files, unused files and install state get the mod's <see cref="ModMetadata.Id"/>, and a mod without an install state starts as "not installed, not wanted".
    /// </summary>
    public async Task AddModAsync(Mod newMod, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenAsync(cancellationToken);

        AddMod(database, newMod);
        await database.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Bring a mod in line with a copy from the Api: add it when it is new, otherwise update its metadata, files and unused files and leave this device's own install
    ///  state alone.
    /// </summary>
    public async Task UpsertModAsync(Mod updatedMod, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenAsync(cancellationToken);
        // From the read on: the mod and its lists are read by separate queries, and no other write may come between them or between the read and this one.
        await using IDbContextTransaction transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        Mod? existingMod = await FindModWithFilesAsync(database, updatedMod.Id, cancellationToken);
        if (existingMod is null)
            AddMod(database, updatedMod);
        else
            UpdateMod(database, existingMod, updatedMod);

        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>
    /// Save a mod that was edited.
    /// When it now changes the same game files as other mods in a group that does not allow that (<see cref="ModGroup.AllowsOverlappingMods"/>), those mods leave the
    ///  group if <paramref name="agreedOverlaps"/> has all of them; otherwise nothing is saved.
    /// Returns the overlaps that stopped the save, or an empty list when the mod was saved.
    /// </summary>
    /// <exception cref="InvalidOperationException">There is no mod with that id.</exception>
    public async Task<IReadOnlyList<ModGroupOverlap>> SaveEditedModAsync(
        Mod editedMod, IReadOnlyList<ModGroupOverlap> agreedOverlaps, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenAsync(cancellationToken);
        // From the read on: no mod may join one of the groups between the check and the save.
        await using IDbContextTransaction transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        Mod existingMod = await FindModWithFilesAsync(database, editedMod.Id, cancellationToken)
            ?? throw new InvalidOperationException($"The edited mod {editedMod.Id} is not in the catalog.");

        // Only the added files are checked, so an edit that adds none is never refused.
        IEnumerable<string> addedTargetPathQuery =
            from file in editedMod.Files
            where existingMod.Files.All(existingFile => existingFile.TargetPath != file.TargetPath)
            select file.TargetPath;

        List<string> addedTargetPaths = addedTargetPathQuery.ToList();
        List<ModGroupMember> overlappingMembers = await ModGroupStore.FindEditOverlappingMembersAsync(database, editedMod.Id, addedTargetPaths, cancellationToken);
        List<ModGroupOverlap> overlaps = ModGroupStore.CreateOverlaps(overlappingMembers);
        if (!overlaps.All(overlap => overlap.IsCoveredBy(agreedOverlaps)))
            return overlaps;

        database.ModGroupMembers.RemoveRange(overlappingMembers);
        UpdateMod(database, existingMod, editedMod);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return [];
    }

    /// <summary>
    /// Remove the mod with this id, with its files and install state.
    /// Does nothing when there is no such mod.
    /// </summary>
    public async Task RemoveModAsync(Guid modId, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenAsync(cancellationToken);

        IQueryable<Mod> query =
            from mod in database.Mods
            where mod.Id == modId
            select mod;

        Mod? removedMod = await query.FirstOrDefaultAsync(cancellationToken);
        if (removedMod is null)
            return;

        database.Mods.Remove(removedMod);
        await database.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Record that the mod server no longer has this mod, which the phone keeps until it is uninstalled.
    /// Only a mod that may be in the game is marked: the stored install state decides, not the one the caller read before; false when the mod is not installed.
    /// </summary>
    public async Task<bool> TryMarkDeletedOnModServerAsync(Guid modId, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenAsync(cancellationToken);

        IQueryable<ModInstallState> query =
            from state in database.ModInstallStates
            where state.ModId == modId
            select state;

        ModInstallState? installState = await query.FirstOrDefaultAsync(cancellationToken);
        if (installState is null || installState.Status == ModInstallStatus.NotInstalled)
            return false;

        installState.IsDeletedOnModServer = true;
        await database.SaveChangesAsync(cancellationToken);

        return true;
    }

    /// <summary>
    /// Record what is really installed for a mod.
    /// The phone alone decides this.
    /// A mod that is not installed has no written files any more; any other status keeps the files the last install wrote, as they may still be in the game.
    /// </summary>
    /// <exception cref="DbUpdateException">There is no mod with that id.</exception>
    public async Task SetInstallStateAsync(Guid modId, ModInstallStatus status, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenAsync(cancellationToken);

        ModInstallState installState = await FindOrAddInstallStateAsync(database, modId, cancellationToken);
        installState.Status = status;
        if (status == ModInstallStatus.NotInstalled)
            installState.Files.Clear();

        await database.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Record what is really installed for a mod, with the files of it that are (or, during an install, may be) in the game, in place of the ones recorded before.
    /// </summary>
    /// <exception cref="DbUpdateException">There is no mod with that id.</exception>
    public async Task SetInstallStateAsync(Guid modId, ModInstallStatus status, IReadOnlyList<InstalledModFile> filesInGame, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenAsync(cancellationToken);

        ModInstallState installState = await FindOrAddInstallStateAsync(database, modId, cancellationToken);
        installState.Status = status;

        Dictionary<string, InstalledModFile> filesByPath = filesInGame.DistinctBy(file => file.TargetPath).ToDictionary(file => file.TargetPath);
        installState.Files.RemoveAll(file => !filesByPath.ContainsKey(file.TargetPath));

        // A path recorded before keeps its row, with the new content; the key of a row never changes.
        foreach (InstalledModFile fileInGame in filesByPath.Values)
        {
            InstalledModFile? recordedFile = installState.Files.Find(file => file.TargetPath == fileInGame.TargetPath);
            if (recordedFile is null)
            {
                recordedFile = new InstalledModFile { ModId = modId, TargetPath = fileInGame.TargetPath };
                installState.Files.Add(recordedFile);
            }

            recordedFile.ContentHash = fileInGame.ContentHash;
            recordedFile.ContentLength = fileInGame.ContentLength;
        }

        await database.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Adds <paramref name="newMod"/> to <paramref name="database"/> without saving.
    /// Its files, unused files and install state get the mod's id, and a mod without an install state starts as "not installed, not wanted".
    /// Also used by the draft store, which adds the mod in the same step as it removes the draft.
    /// </summary>
    internal static void AddMod(ModCatalogDbContext database, Mod newMod)
    {
        foreach (ModFile file in newMod.Files)
            file.ModId = newMod.Id;

        foreach (ModUnusedFile unusedFile in newMod.UnusedFiles)
            unusedFile.ModId = newMod.Id;

        newMod.InstallState ??= new ModInstallState();
        newMod.InstallState.ModId = newMod.Id;

        database.Mods.Add(newMod);
    }

    private static async Task<Mod?> FindModWithFilesAsync(ModCatalogDbContext database, Guid modId, CancellationToken cancellationToken)
    {
        IQueryable<Mod> query =
            from mod in database.Mods
                .Include(entity => entity.Files)
                .Include(entity => entity.UnusedFiles)
            where mod.Id == modId
            select mod;

        return await query.FirstOrDefaultAsync(cancellationToken);
    }

    private static async Task<ModInstallState> FindOrAddInstallStateAsync(ModCatalogDbContext database, Guid modId, CancellationToken cancellationToken)
    {
        IQueryable<ModInstallState> query =
            from state in database.ModInstallStates.Include(entity => entity.Files)
            where state.ModId == modId
            select state;

        ModInstallState? installState = await query.FirstOrDefaultAsync(cancellationToken);
        if (installState is not null)
            return installState;

        installState = new ModInstallState { ModId = modId };
        database.ModInstallStates.Add(installState);

        return installState;
    }

    // Copies the metadata, the files and the unused files of the new version onto the stored mod; its install state is not touched.
    private static void UpdateMod(ModCatalogDbContext database, Mod existingMod, Mod updatedMod)
    {
        UpdateUnusedFiles(database, existingMod, updatedMod);

        database.Entry(existingMod).CurrentValues.SetValues(updatedMod);

        IEnumerable<ModFile> removedFileQuery =
            from file in existingMod.Files
            where updatedMod.Files.All(updatedFile => updatedFile.Id != file.Id)
            select file;

        List<ModFile> removedFiles = removedFileQuery.ToList();

        foreach (ModFile removedFile in removedFiles)
            existingMod.Files.Remove(removedFile);

        foreach (ModFile updatedFile in updatedMod.Files)
        {
            updatedFile.ModId = updatedMod.Id;

            ModFile? existingFile = existingMod.Files.FirstOrDefault(file => file.Id == updatedFile.Id);
            if (existingFile is null)
            {
                database.ModFiles.Add(updatedFile);
                existingMod.Files.Add(updatedFile);
            }
            else
            {
                database.Entry(existingFile).CurrentValues.SetValues(updatedFile);
            }
        }
    }

    private static void UpdateUnusedFiles(ModCatalogDbContext database, Mod existingMod, Mod updatedMod)
    {
        existingMod.UnusedFiles.RemoveAll(file => updatedMod.UnusedFiles.All(updatedFile => updatedFile.Id != file.Id));

        foreach (ModUnusedFile updatedFile in updatedMod.UnusedFiles)
        {
            updatedFile.ModId = updatedMod.Id;

            ModUnusedFile? existingFile = existingMod.UnusedFiles.Find(file => file.Id == updatedFile.Id);
            if (existingFile is null)
            {
                database.ModUnusedFiles.Add(updatedFile);
                existingMod.UnusedFiles.Add(updatedFile);
            }
            else
            {
                database.Entry(existingFile).CurrentValues.SetValues(updatedFile);
            }
        }
    }
}
