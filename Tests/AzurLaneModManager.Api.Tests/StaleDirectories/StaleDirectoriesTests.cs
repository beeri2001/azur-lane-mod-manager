using System.Net;
using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.Core.Mods;
using AzurLaneModManager.Core.Requests;
using AzurLaneModManager.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.Api.Tests.StaleDirectories;

public sealed class StaleDirectoriesTests
{
    // Older than ModLibraryStorage.StaleAfter, set on the folders instead of waiting.
    private static readonly TimeSpan OldAge = ModLibraryStorage.StaleAfter + TimeSpan.FromMinutes(1);

    [Fact]
    public async Task ListsOnlyAnOldFolderThatBelongsToNoModAndNoDraft()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Library library = await Library.CreateAsync(host);

        List<StaleDirectoryInfo> staleDirectories = await GetStaleDirectoriesAsync(host);

        StaleDirectoryInfo staleDirectory = Assert.Single(staleDirectories);
        Assert.Equal(Path.GetFileName(library.OrphanFolder), staleDirectory.Name);
        Assert.Equal(2, staleDirectory.FileCount);
        Assert.Equal(Library.OrphanFileLength * 2, staleDirectory.TotalBytes);
    }

    [Fact]
    public async Task DoesNotListAnOrphanFolderThatWasWrittenRecently()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        CreateOrphanFolder(host, "recent orphan");

        List<StaleDirectoryInfo> staleDirectories = await GetStaleDirectoriesAsync(host);

        Assert.Empty(staleDirectories);
    }

    [Fact]
    public async Task DeletesOnlyTheStaleFolders()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Library library = await Library.CreateAsync(host);

        using HttpResponseMessage response = await host.SendAsync(new DeleteStaleDirectoriesRequest());
        DeleteStaleDirectoriesResult result = await ApiTestHost.ReadJsonAsync<DeleteStaleDirectoriesResult>(response);

        Assert.Equal([Path.GetFileName(library.OrphanFolder)], result.DeletedNames);
        Assert.Empty(result.Failures);
        Assert.False(Directory.Exists(library.OrphanFolder));
        Assert.True(Directory.Exists(library.ModFolder));
        Assert.True(Directory.Exists(library.DraftFolder));
        Assert.Empty(await GetStaleDirectoriesAsync(host));
    }

    [Fact]
    public async Task ReportsAFolderThatCannotBeDeletedAndStillDeletesTheRest()
    {
        // Only Windows refuses to delete a file that is open; Linux deletes it anyway.
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Needs Windows: only there does an open file block deleting it.");
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        string lockedFolder = CreateOrphanFolder(host, "locked orphan");
        string freeFolder = CreateOrphanFolder(host, "free orphan");
        MakeOld(lockedFolder);
        MakeOld(freeFolder);

        DeleteStaleDirectoriesResult result;
        string lockedFile = Directory.GetFiles(lockedFolder)[0];
        await using (FileStream openFile = new FileStream(lockedFile, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            using HttpResponseMessage response = await host.SendAsync(new DeleteStaleDirectoriesRequest());
            result = await ApiTestHost.ReadJsonAsync<DeleteStaleDirectoriesResult>(response);
        }

        StaleDirectoryFailure failure = Assert.Single(result.Failures);
        Assert.Equal(Path.GetFileName(lockedFolder), failure.Name);
        Assert.NotEmpty(failure.Reason);
        Assert.Equal([Path.GetFileName(freeFolder)], result.DeletedNames);
        Assert.False(Directory.Exists(freeFolder));
    }

    private static async Task<List<StaleDirectoryInfo>> GetStaleDirectoriesAsync(ApiTestHost host)
    {
        using HttpResponseMessage response = await host.SendAsync(new GetStaleDirectoriesRequest());
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await ApiTestHost.ReadJsonAsync<List<StaleDirectoryInfo>>(response);
    }

    // A folder in the library that no mod and no draft points to, as an interrupted import or remove leaves behind.
    private static string CreateOrphanFolder(ApiTestHost host, string name)
    {
        StorageLocations storageLocations = host.Services.GetRequiredService<StorageLocations>();
        string folder = Path.Combine(storageLocations.ModLibraryDirectory, name);
        Directory.CreateDirectory(Path.Combine(folder, "painting"));
        File.WriteAllBytes(Path.Combine(folder, "painting", "first"), new byte[Library.OrphanFileLength]);
        File.WriteAllBytes(Path.Combine(folder, "second"), new byte[Library.OrphanFileLength]);

        return folder;
    }

    // Makes a folder look as if nothing was written to it for longer than the stale age.
    private static void MakeOld(string folder)
    {
        DateTime oldTime = DateTime.UtcNow - OldAge;

        foreach (string file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
            File.SetLastWriteTimeUtc(file, oldTime);

        foreach (string subfolder in Directory.EnumerateDirectories(folder, "*", SearchOption.AllDirectories))
            Directory.SetLastWriteTimeUtc(subfolder, oldTime);

        Directory.SetLastWriteTimeUtc(folder, oldTime);
    }

    /// <summary>
    /// A library with a committed mod, an open draft that received a file, and an orphan folder, all three old.
    /// </summary>
    private sealed class Library
    {
        public const int OrphanFileLength = 100;

        private Library(string modFolder, string draftFolder, string orphanFolder)
        {
            ModFolder = modFolder;
            DraftFolder = draftFolder;
            OrphanFolder = orphanFolder;
        }

        public string ModFolder { get; }

        public string DraftFolder { get; }

        public string OrphanFolder { get; }

        public static async Task<Library> CreateAsync(ApiTestHost host)
        {
            Mod mod = await TestMod.Factory.Create("Committed mod").UploadAndCommitAsync(host);
            TestMod draftMod = TestMod.Factory.Create("Open draft");
            Guid draftId = await draftMod.StartDraftAsync(host);
            using HttpResponseMessage upload = await draftMod.UploadFileAsync(host, draftId, draftMod.Files.Keys.First());
            Library library = new Library(
                host.GetModFolder(mod.Id, mod.Name),
                host.GetModFolder(draftId, draftMod.Start.Name),
                CreateOrphanFolder(host, "orphan"));

            MakeOld(library.ModFolder);
            MakeOld(library.DraftFolder);
            MakeOld(library.OrphanFolder);

            return library;
        }
    }
}
