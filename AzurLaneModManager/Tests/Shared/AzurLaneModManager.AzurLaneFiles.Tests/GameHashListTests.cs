using System.Text;
using AzurLaneModManager.AzurLaneFiles.Exceptions;
using AzurLaneModManager.AzurLaneFiles.Files;
using AzurLaneModManager.AzurLaneFiles.HashLists;

namespace AzurLaneModManager.AzurLaneFiles.Tests;

public sealed class GameHashListTests
{
    private const string PaintingMd5 = "c6053563cd353d470d14ceb46fefd337";
    private const string BackgroundMd5 = "6d612452748e907522add474ea8e60f8";

    private readonly GameHashListParser _parser = new GameHashListParser();

    [Fact]
    public async Task TheParserReadsEachLineAsAGamePathItsSizeAndItsMd5()
    {
        string text = $"painting/adiliao_2_bj_tex,78849,{PaintingMd5}\nbg/bg_aircraft_future,255741,{BackgroundMd5}\n";

        IReadOnlyList<GameHashListEntry> entries = await _parser.ParseAsync(new StringReader(text), CancellationToken.None);

        Assert.Equal(2, entries.Count);
        GameHashListEntry first = entries[0];
        Assert.Equal("AssetBundles/painting/adiliao_2_bj_tex", first.TargetPath);
        Assert.Equal(78849, first.Length);
        Assert.Equal(PaintingMd5, first.Md5);
    }

    [Fact]
    public async Task TheParserLeavesOutEmptyAndUnreadableLines()
    {
        string text = $"\r\npainting/adiliao_2_bj_tex,78849,{PaintingMd5}\r\nnot a line\r\npainting/x,not a size,{PaintingMd5}\r\npainting/y,12,\r\n";

        IReadOnlyList<GameHashListEntry> entries = await _parser.ParseAsync(new StringReader(text), CancellationToken.None);

        GameHashListEntry entry = Assert.Single(entries);
        Assert.Equal("AssetBundles/painting/adiliao_2_bj_tex", entry.TargetPath);
    }

    [Fact]
    public async Task APathWithACommaKeepsIt()
    {
        string text = $"painting/odd,name,78849,{PaintingMd5}\n";

        IReadOnlyList<GameHashListEntry> entries = await _parser.ParseAsync(new StringReader(text), CancellationToken.None);

        Assert.Equal("AssetBundles/painting/odd,name", Assert.Single(entries).TargetPath);
    }

    [Fact]
    public void AFileIsTheGamesOwnBySizeOnlyWhenItIsListedWithThatSize()
    {
        GameHashList list = new GameHashList([new GameHashListEntry("AssetBundles/painting/a", 100, PaintingMd5)]);

        Assert.True(list.IsGameOwnSize("AssetBundles/painting/a", 100));
        Assert.False(list.IsGameOwnSize("AssetBundles/painting/a", 101));
        Assert.False(list.IsGameOwnSize("AssetBundles/painting/b", 100));
    }

    [Fact]
    public void AFileIsTheGamesOwnOnlyWhenItsSizeAndMd5AreBothTheEntrys()
    {
        GameHashList list = new GameHashList([new GameHashListEntry("AssetBundles/painting/a", 100, PaintingMd5)]);

        Assert.True(list.IsGameOwnFile("AssetBundles/painting/a", 100, PaintingMd5.ToUpperInvariant()));
        Assert.False(list.IsGameOwnFile("AssetBundles/painting/a", 100, BackgroundMd5));
        Assert.False(list.IsGameOwnFile("AssetBundles/painting/a", 99, PaintingMd5));
        Assert.False(list.IsGameOwnFile("AssetBundles/painting/b", 100, PaintingMd5));
    }

    [Fact]
    public async Task TheReaderCombinesEveryHashListInTheGamesFilesDirectory()
    {
        ListedFileReader fileReader = new ListedFileReader();
        fileReader.Add("hashes.csv", $"bg/bg_aircraft_future,255741,{BackgroundMd5}\n");
        fileReader.Add("hashes-painting.csv", $"painting/adiliao_2_bj_tex,78849,{PaintingMd5}\n");
        fileReader.Add("version.txt", "9.3.384");
        fileReader.Add("other.csv", $"painting/other,1,{PaintingMd5}\n");
        GameHashListReader reader = new GameHashListReader(fileReader, _parser);

        GameHashList? list = await reader.ReadAsync(CancellationToken.None);

        Assert.NotNull(list);
        Assert.Equal(2, list.Count);
        Assert.True(list.IsGameOwnSize("AssetBundles/bg/bg_aircraft_future", 255741));
        Assert.True(list.IsGameOwnSize("AssetBundles/painting/adiliao_2_bj_tex", 78849));
        Assert.False(list.IsGameOwnSize("AssetBundles/painting/other", 1));
    }

    [Fact]
    public async Task TheReaderGivesNoListWhenTheGameHasNone()
    {
        ListedFileReader fileReader = new ListedFileReader();
        fileReader.Add("version.txt", "9.3.384");
        GameHashListReader reader = new GameHashListReader(fileReader, _parser);

        GameHashList? list = await reader.ReadAsync(CancellationToken.None);

        Assert.Null(list);
    }

    // The game's files directory with a few files directly in it.
    private sealed class ListedFileReader : IAzurLaneFileReader
    {
        private readonly Dictionary<string, string> _files = new Dictionary<string, string>(StringComparer.Ordinal);

        public void Add(string name, string content) =>
            _files[$"{AzurLaneGamePaths.GameFilesPath}/{name}"] = content;

        public Task<bool> ExistsAsync(string path, CancellationToken cancellationToken = default) =>
            Task.FromResult(_files.ContainsKey(path));

        public Task<bool> DirectoryExistsAsync(string path, CancellationToken cancellationToken = default) =>
            Task.FromResult(path == AzurLaneGamePaths.GameFilesPath);

        public Task<IReadOnlyList<AzurLaneFileEntry>> ListAsync(string directoryPath, CancellationToken cancellationToken = default)
        {
            if (directoryPath != AzurLaneGamePaths.GameFilesPath)
                throw new AzurLaneFileNotFoundException(directoryPath);

            IEnumerable<AzurLaneFileEntry> query =
                from file in _files
                select new AzurLaneFileEntry(file.Key[(file.Key.LastIndexOf('/') + 1)..], file.Key, false, file.Value.Length, DateTimeOffset.UnixEpoch);

            return Task.FromResult<IReadOnlyList<AzurLaneFileEntry>>(query.ToList());
        }

        public Task<IReadOnlyList<AzurLaneFileEntry>> ListFilesInTreeAsync(string directoryPath, CancellationToken cancellationToken = default) =>
            ListAsync(directoryPath, cancellationToken);

        public Task<Stream> OpenReadAsync(string path, CancellationToken cancellationToken = default)
        {
            if (!_files.TryGetValue(path, out string? content))
                throw new AzurLaneFileNotFoundException(path);

            return Task.FromResult<Stream>(new MemoryStream(Encoding.UTF8.GetBytes(content)));
        }

        // Reading the hash lists never hashes files.
        public Task<IReadOnlyDictionary<string, string>> HashFilesAsync(IReadOnlyCollection<string> paths, AzurLaneFileHashAlgorithm algorithm,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
