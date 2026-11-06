using System.Net;
using System.Security.Cryptography;
using AzurLaneModManager.ApiContract.Requests.Drafts;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Mods.Drafts;

namespace AzurLaneModManager.Api.Tests.Support;

/// <summary>
/// A generated mod: its metadata and a few small files of random bytes, and a preview image and a card image when asked for.
/// Never one of the user's real mods.
/// </summary>
public sealed class TestMod
{
    // A 1x1 PNG and a 1x1 JPEG: the Api tells them apart by their first bytes.
    public static readonly byte[] PngImage = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNkYPhfDwAChwGA60e6kgAAAABJRU5ErkJggg==");

    public static readonly byte[] JpegImage = Convert.FromBase64String(
        "/9j/4AAQSkZJRgABAQEASABIAAD/2wBDAP//////////////////////////////////////////////////////////////////////" +
        "////////////////wgALCAABAAEBAREA/8QAFBABAAAAAAAAAAAAAAAAAAAAAP/aAAgBAQABPxA=");

    private TestMod(ModDraftStart start, IReadOnlyDictionary<string, byte[]> files, IReadOnlyDictionary<string, byte[]> unusedFiles, byte[]? preview, byte[]? cardImage)
    {
        Start = start;
        Files = files;
        UnusedFiles = unusedFiles;
        Preview = preview;
        CardImage = cardImage;
    }

    public ModDraftStart Start { get; }

    /// <summary>
    /// The files by their game path, in the order they were announced.
    /// </summary>
    public IReadOnlyDictionary<string, byte[]> Files { get; }

    /// <summary>
    /// The unused files by their path inside the mod's directory, in the order they were announced.
    /// </summary>
    public IReadOnlyDictionary<string, byte[]> UnusedFiles { get; }

    public byte[]? Preview { get; }

    public byte[]? CardImage { get; }

    /// <summary>
    /// The SHA-256 of some bytes, as lower-case hex: how the Api reports a file's hash.
    /// </summary>
    public static string HashOf(byte[] content) =>
        Convert.ToHexString(SHA256.HashData(content)).ToLowerInvariant();

    /// <summary>
    /// Start a draft for this mod, with a new id, and return the id.
    /// </summary>
    public async Task<Guid> StartDraftAsync(ApiTestHost host)
    {
        Guid modId = Guid.NewGuid();
        using HttpResponseMessage response = await host.SendAsync(new StartModDraftRequest(modId, Start));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return modId;
    }

    /// <summary>
    /// Send one of this mod's files to its draft.
    /// </summary>
    public Task<HttpResponseMessage> UploadFileAsync(ApiTestHost host, Guid modId, string targetPath) =>
        host.SendAsync(new UploadModDraftFileRequest(modId, targetPath, new MemoryStream(Files[targetPath])));

    /// <summary>
    /// Send one of this mod's unused files to its draft.
    /// </summary>
    public Task<HttpResponseMessage> UploadUnusedFileAsync(ApiTestHost host, Guid modId, string path) =>
        host.SendAsync(new UploadModDraftUnusedFileRequest(modId, path, new MemoryStream(UnusedFiles[path])));

    /// <summary>
    /// Start a draft, send every file, unused file, the preview and the card image, and commit.
    /// Returns the committed mod.
    /// </summary>
    public async Task<Mod> UploadAndCommitAsync(ApiTestHost host)
    {
        Guid modId = await StartDraftAsync(host);

        foreach (string targetPath in Files.Keys)
        {
            using HttpResponseMessage uploadResponse = await UploadFileAsync(host, modId, targetPath);
            Assert.Equal(HttpStatusCode.OK, uploadResponse.StatusCode);
        }

        foreach (string path in UnusedFiles.Keys)
        {
            using HttpResponseMessage uploadResponse = await UploadUnusedFileAsync(host, modId, path);
            Assert.Equal(HttpStatusCode.OK, uploadResponse.StatusCode);
        }

        if (Preview is not null)
        {
            using HttpResponseMessage previewResponse =
                await host.SendAsync(new UploadModDraftPreviewRequest(modId, new MemoryStream(Preview)));
            Assert.Equal(HttpStatusCode.NoContent, previewResponse.StatusCode);
        }

        if (CardImage is not null)
        {
            using HttpResponseMessage cardImageResponse =
                await host.SendAsync(new UploadModDraftCardImageRequest(modId, new MemoryStream(CardImage)));
            Assert.Equal(HttpStatusCode.NoContent, cardImageResponse.StatusCode);
        }

        using HttpResponseMessage commitResponse = await host.SendAsync(new CommitModDraftRequest(modId));
        Assert.Equal(HttpStatusCode.Created, commitResponse.StatusCode);

        return await ApiTestHost.ReadJsonAsync<Mod>(commitResponse);
    }

    /// <summary>
    /// Generates test mods.
    /// </summary>
    public static class Factory
    {
        /// <summary>
        /// A mod named <paramref name="name"/> with <paramref name="fileCount"/> files of random bytes, and an unused file of random bytes at each of
        ///  <paramref name="unusedFilePaths"/>.
        /// </summary>
        public static TestMod Create(string name, int fileCount = 2, byte[]? preview = null, byte[]? cardImage = null, IReadOnlyList<string>? unusedFilePaths = null)
        {
            string directoryName = name.Replace(' ', '_').ToLowerInvariant();
            Dictionary<string, byte[]> files = [];

            for (int fileIndex = 0; fileIndex < fileCount; fileIndex++)
            {
                byte[] content = new byte[1000 + (fileIndex * 500)];
                Random.Shared.NextBytes(content);
                files[$"AssetBundles/painting/{directoryName}_{fileIndex}"] = content;
            }

            Dictionary<string, byte[]> unusedFiles = [];
            foreach (string path in unusedFilePaths ?? [])
            {
                byte[] content = new byte[300];
                Random.Shared.NextBytes(content);
                unusedFiles[path] = content;
            }

            ModDraftStart start = new ModDraftStart
            {
                Name = name,
                Category = "skin",
                FilePaths = files.Keys.ToList(),
                UnusedFilePaths = unusedFiles.Keys.ToList(),
                HasPreviewImage = preview is not null,
                HasCardImage = cardImage is not null
            };

            return new TestMod(start, files, unusedFiles, preview, cardImage);
        }
    }
}
