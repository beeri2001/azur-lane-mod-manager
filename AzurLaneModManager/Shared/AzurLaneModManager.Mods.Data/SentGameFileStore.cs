using AzurLaneModManager.Mods.Install;
using Microsoft.EntityFrameworkCore;

namespace AzurLaneModManager.Mods.Data;

/// <summary>
/// Reads and writes the game files the phone sent to the mod server to import (<see cref="SentGameFile"/>), in the phone's copy of the catalog.
/// </summary>
public sealed class SentGameFileStore
{
    private readonly ModCatalogDatabase _database;

    public SentGameFileStore(ModCatalogDatabase database)
    {
        _database = database;
    }

    /// <summary>
    /// Every file sent so far.
    /// </summary>
    public async Task<IReadOnlyList<SentGameFile>> GetSentFilesAsync(CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenForReadingAsync(cancellationToken);

        return await database.SentGameFiles.AsNoTracking().ToListAsync(cancellationToken);
    }

    /// <summary>
    /// How many files were sent so far.
    /// </summary>
    public async Task<int> CountAsync(CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenForReadingAsync(cancellationToken);

        return await database.SentGameFiles.CountAsync(cancellationToken);
    }

    /// <summary>
    /// Forget every file sent so far, so a scan offers them again.
    /// </summary>
    public async Task ClearAsync(CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenAsync(cancellationToken);

        await database.SentGameFiles.ExecuteDeleteAsync(cancellationToken);
    }

    /// <summary>
    /// Record <paramref name="files"/> as sent, each in place of what was recorded for its path before.
    /// </summary>
    public async Task SaveAsync(IReadOnlyList<SentGameFile> files, CancellationToken cancellationToken = default)
    {
        await using ModCatalogDbContext database = await _database.OpenAsync(cancellationToken);

        foreach (SentGameFile file in files.DistinctBy(file => file.TargetPath))
        {
            SentGameFile? recorded = await database.SentGameFiles.FindAsync([file.TargetPath], cancellationToken);
            if (recorded is null)
            {
                recorded = new SentGameFile { TargetPath = file.TargetPath };
                database.SentGameFiles.Add(recorded);
            }

            recorded.ContentLength = file.ContentLength;
            recorded.LastWriteTimeUtc = file.LastWriteTimeUtc;
            recorded.ContentHash = file.ContentHash;
        }

        await database.SaveChangesAsync(cancellationToken);
    }
}
