using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.ApiContract.Requests.Mods;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Data;
using AzurLaneModManager.Mods.Edits;

namespace AzurLaneModManager.Api.Endpoints.Mods;

/// <summary>
/// Copies a mod under another name: its files and preview into a directory of the copy's own, then the copy into the
/// catalog. When copying fails, what was copied so far is deleted and the catalog is not touched. Answers 201 with the
/// copy.
/// </summary>
public sealed class DuplicateModEndpoint : ApiEndpoint
{
    public override void Map(WebApplication app) =>
        app.MapPost(DuplicateModRequest.Route, HandleAsync);

    private static async Task<IResult> HandleAsync(
        Guid modId,
        ModDuplicate duplicate,
        ModCatalogStore modCatalogStore,
        ModDraftStore modDraftStore,
        ModLibraryStorage modLibraryStorage,
        CancellationToken cancellationToken)
    {
        Mod? mod = await modCatalogStore.GetModAsync(modId, cancellationToken);
        if (mod is null)
            return TypedResults.NotFound();

        string name = duplicate.Name.Trim();
        if (name.Length == 0)
            return TypedResults.Problem("The copy needs a name.", statusCode: StatusCodes.Status400BadRequest);

        if (await modCatalogStore.ModNameExistsAsync(name, cancellationToken) || await modDraftStore.DraftNameExistsAsync(name, cancellationToken))
            return TypedResults.Problem($"A mod named '{name}' already exists, or is being drafted.", statusCode: StatusCodes.Status409Conflict);

        Mod copy = CreateCopy(mod, name);

        try
        {
            modLibraryStorage.CopyMod(mod, copy);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return TypedResults.Problem($"Could not copy the files of '{mod.Name}': {exception.Message}", statusCode: StatusCodes.Status409Conflict);
        }

        await modCatalogStore.AddModAsync(copy, cancellationToken);

        return TypedResults.Created($"/mods/{copy.Id}", await modCatalogStore.GetModAsync(copy.Id, cancellationToken) ?? copy);
    }

    // The same mod under a new id and name, as if it was just imported: its files and unused files are new entries with
    // the same content.
    private static Mod CreateCopy(Mod mod, string name)
    {
        Guid copyId = Guid.NewGuid();
        DateTime now = DateTime.UtcNow;

        IEnumerable<ModFile> query =
            from file in mod.Files
            select new ModFile { Id = Guid.NewGuid(), ModId = copyId, TargetPath = file.TargetPath, ContentHash = file.ContentHash, ContentLength = file.ContentLength };

        IEnumerable<ModUnusedFile> unusedFileQuery =
            from file in mod.UnusedFiles
            select new ModUnusedFile { Id = Guid.NewGuid(), ModId = copyId, Path = file.Path, ContentHash = file.ContentHash, ContentLength = file.ContentLength };

        return new Mod
        {
            Id = copyId,
            Name = name,
            Description = mod.Description,
            Authors = mod.Authors.ToList(),
            Source = mod.Source,
            Category = mod.Category,
            SubCategory = mod.SubCategory,
            ShipIds = mod.ShipIds.ToList(),
            Tags = mod.Tags.ToList(),
            ImportedAt = now,
            HasPreviewImage = mod.HasPreviewImage,
            HasCardImage = mod.HasCardImage,
            PreviewPlacement = mod.PreviewPlacement.Copy(),
            LastChangedAt = now,
            Revision = 1,
            Files = query.ToList(),
            UnusedFiles = unusedFileQuery.ToList()
        };
    }
}
