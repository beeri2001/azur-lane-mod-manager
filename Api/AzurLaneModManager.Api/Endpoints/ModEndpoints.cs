using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.Core.Mods;
using AzurLaneModManager.Core.Requests;
using AzurLaneModManager.Data;

namespace AzurLaneModManager.Api.Endpoints;

/// <summary>
/// The read side of the catalog, used by the phone and the desktop app.
/// </summary>
public static class ModEndpoints
{
    private const string BinaryContentType = "application/octet-stream";
    private const string PngContentType = "image/png";
    private const string JpegContentType = "image/jpeg";

    public static void MapModEndpoints(this WebApplication app)
    {
        app.MapGet(GetModsRequest.Route, GetModsAsync);
        app.MapGet(GetModRequest.Route, GetModAsync);
        app.MapGet(GetModFileRequest.Route, GetFileAsync);
        app.MapGet(GetModPreviewRequest.Route, GetPreviewAsync);
    }

    private static async Task<IResult> GetModsAsync(ModCatalogStore modCatalogStore, CancellationToken cancellationToken)
    {
        return TypedResults.Ok(await modCatalogStore.GetModsAsync(cancellationToken));
    }

    private static async Task<IResult> GetModAsync(Guid modId, ModCatalogStore modCatalogStore, CancellationToken cancellationToken)
    {
        Mod? mod = await modCatalogStore.GetModAsync(modId, cancellationToken);

        return mod is null ? TypedResults.NotFound() : TypedResults.Ok(mod);
    }

    private static async Task<IResult> GetFileAsync(Guid modId, Guid fileId, ModCatalogStore modCatalogStore, ModLibraryStorage modLibraryStorage, CancellationToken cancellationToken)
    {
        ModFile? file = await modCatalogStore.FindFileAsync(modId, fileId, cancellationToken);
        string? path = file is null ? null : modLibraryStorage.FindFile(file.Id);

        return path is null ? TypedResults.NotFound() : TypedResults.PhysicalFile(path, BinaryContentType, enableRangeProcessing: true);
    }

    private static async Task<IResult> GetPreviewAsync(Guid modId, ModCatalogStore modCatalogStore, ModLibraryStorage modLibraryStorage, CancellationToken cancellationToken)
    {
        Mod? mod = await modCatalogStore.GetModAsync(modId, cancellationToken);
        string? path = mod is null || !mod.HasPreviewImage ? null : modLibraryStorage.FindPreview(modId);

        return path is null ? TypedResults.NotFound() : TypedResults.PhysicalFile(path, GetImageContentType(path));
    }

    // The preview is stored without an extension, so the type is read from the file's first bytes.
    private static string GetImageContentType(string path)
    {
        byte[] header = new byte[4];
        using FileStream stream = File.OpenRead(path);
        int readCount = stream.Read(header, 0, header.Length);

        if (readCount == header.Length && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47)
            return PngContentType;

        if (readCount >= 2 && header[0] == 0xFF && header[1] == 0xD8)
            return JpegContentType;

        return BinaryContentType;
    }
}
