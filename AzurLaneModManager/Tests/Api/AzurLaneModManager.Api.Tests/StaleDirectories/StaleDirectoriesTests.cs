using System.Net;
using AzurLaneModManager.Api.Storage;
using AzurLaneModManager.Api.Tests.Support;
using AzurLaneModManager.ApiContract.Requests.StaleDirectories;
using AzurLaneModManager.ApiContract.StaleDirectories;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace AzurLaneModManager.Api.Tests.StaleDirectories;

public sealed class StaleDirectoriesTests
{
    // Older than ModLibraryStorage.StaleAfter, set on the directories instead of waiting.
    private static readonly TimeSpan OldAge = ModLibraryStorage.StaleAfter + TimeSpan.FromMinutes(1);

    [Fact]
    public async Task ListsOnlyAnOldDirectoryThatBelongsToNoModAndNoDraft()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Library library = await Library.CreateAsync(host);

        List<StaleDirectoryInfo> staleDirectories = await GetStaleDirectoriesAsync(host);

        StaleDirectoryInfo staleDirectory = Assert.Single(staleDirectories);
        Assert.Equal(Path.GetFileName(library.OrphanDirectory), staleDirectory.Name);
        Assert.Equal(2, staleDirectory.FileCount);
        Assert.Equal(Library.OrphanFileLength * 2, staleDirectory.TotalBytes);
    }

    [Fact]
    public async Task DoesNotListAnOrphanDirectoryThatWasWrittenRecently()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        CreateOrphanDirectory(host, "recent orphan");

        List<StaleDirectoryInfo> staleDirectories = await GetStaleDirectoriesAsync(host);

        Assert.Empty(staleDirectories);
    }

    [Fact]
    public async Task DeletesOnlyTheStaleDirectories()
    {
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        Library library = await Library.CreateAsync(host);

        using HttpResponseMessage response = await host.SendAsync(new DeleteStaleDirectoriesRequest());
        DeleteStaleDirectoriesResult result = await ApiTestHost.ReadJsonAsync<DeleteStaleDirectoriesResult>(response);

        Assert.Equal([Path.GetFileName(library.OrphanDirectory)], result.DeletedNames);
        Assert.Empty(result.Failures);
        Assert.False(Directory.Exists(library.OrphanDirectory));
        Assert.True(Directory.Exists(library.ModDirectory));
        Assert.True(Directory.Exists(library.DraftDirectory));
        Assert.Empty(await GetStaleDirectoriesAsync(host));
    }

    [Fact]
    public async Task ReportsADirectoryThatCannotBeDeletedAndStillDeletesTheRest()
    {
        // Only Windows refuses to delete a file that is open; Linux deletes it anyway.
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Needs Windows: only there does an open file block deleting it.");
        using TemporaryDirectory directory = new TemporaryDirectory();
        await using ApiTestHost host = await ApiTestHost.StartAsync(directory.Path);
        string lockedDirectory = CreateOrphanDirectory(host, "locked orphan");
        string freeDirectory = CreateOrphanDirectory(host, "free orphan");
        MakeOld(lockedDirectory);
        MakeOld(freeDirectory);

        DeleteStaleDirectoriesResult result;
        string lockedFile = Directory.GetFiles(lockedDirectory)[0];
        await using (FileStream openFile = new FileStream(lockedFile, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            using HttpResponseMessage response = await host.SendAsync(new DeleteStaleDirectoriesRequest());
            result = await ApiTestHost.ReadJsonAsync<DeleteStaleDirectoriesResult>(response);
        }

        StaleDirectoryFailure failure = Assert.Single(result.Failures);
        Assert.Equal(Path.GetFileName(lockedDirectory), failure.Name);
        Assert.NotEmpty(failure.Reason);
        Assert.Equal([Path.GetFileName(freeDirectory)], result.DeletedNames);
        Assert.False(Directory.Exists(freeDirectory));
    }

    private static async Task<List<StaleDirectoryInfo>> GetStaleDirectoriesAsync(ApiTestHost host)
    {
        using HttpResponseMessage response = await host.SendAsync(new GetStaleDirectoriesRequest());
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return await ApiTestHost.ReadJsonAsync<List<StaleDirectoryInfo>>(response);
    }

    // A directory in the library that no mod and no draft points to, as an interrupted import or remove leaves behind.
    private static string CreateOrphanDirectory(ApiTestHost host, string name)
    {
        StorageLocations storageLocations = host.Services.GetRequiredService<StorageLocations>();
        string directory = Path.Combine(storageLocations.ModLibraryDirectory, name);
        Directory.CreateDirectory(Path.Combine(directory, "painting"));
        File.WriteAllBytes(Path.Combine(directory, "painting", "first"), new byte[Library.OrphanFileLength]);
        File.WriteAllBytes(Path.Combine(directory, "second"), new byte[Library.OrphanFileLength]);

        return directory;
    }

    // Makes a directory look as if nothing was written to it for longer than the stale age.
    private static void MakeOld(string directory)
    {
        DateTime oldTime = DateTime.UtcNow - OldAge;

        foreach (string file in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories))
            File.SetLastWriteTimeUtc(file, oldTime);

        foreach (string subdirectory in Directory.EnumerateDirectories(directory, "*", SearchOption.AllDirectories))
            Directory.SetLastWriteTimeUtc(subdirectory, oldTime);

        Directory.SetLastWriteTimeUtc(directory, oldTime);
    }

    /// <summary>
    /// A library with a committed mod, an open draft that received a file, and an orphan directory, all three old.
    /// </summary>
    private sealed class Library
    {
        public const int OrphanFileLength = 100;

        private Library(string modDirectory, string draftDirectory, string orphanDirectory)
        {
            ModDirectory = modDirectory;
            DraftDirectory = draftDirectory;
            OrphanDirectory = orphanDirectory;
        }

        public string ModDirectory { get; }

        public string DraftDirectory { get; }

        public string OrphanDirectory { get; }

        public static async Task<Library> CreateAsync(ApiTestHost host)
        {
            Mod mod = await TestMod.Factory.Create("Committed mod").UploadAndCommitAsync(host);
            TestMod draftMod = TestMod.Factory.Create("Open draft");
            Guid draftId = await draftMod.StartDraftAsync(host);
            using HttpResponseMessage upload = await draftMod.UploadFileAsync(host, draftId, draftMod.Files.Keys.First());
            Library library = new Library(
                host.GetModDirectory(mod.Id, mod.Name),
                host.GetModDirectory(draftId, draftMod.Start.Name),
                CreateOrphanDirectory(host, "orphan"));

            MakeOld(library.ModDirectory);
            MakeOld(library.DraftDirectory);
            MakeOld(library.OrphanDirectory);

            return library;
        }
    }
}
