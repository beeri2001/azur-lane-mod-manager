using System.Net;
using System.Net.Http.Headers;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiSearch.Discovery;
using AzurLaneModManager.DesktopApp.ApiIntegration.Clients;
using AzurLaneModManager.DesktopApp.ApiIntegration.Images;
using AzurLaneModManager.Mods;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Tests;

public sealed class CardImageCacheTests : IDisposable
{
    private static readonly DiscoveredApi Api = new DiscoveredApi(AppIdentity.Name, new Uri("http://127.0.0.1:36363/"));
    private static readonly byte[] CardImageFile = [1, 2, 3];
    private static readonly byte[] PreviewFile = [4, 5, 6, 7];

    private readonly TemporaryDirectory _directory = new TemporaryDirectory();
    private readonly ImageServer _server = new ImageServer();
    private readonly CardImageCache _cache;

    public CardImageCacheTests()
    {
        _cache = new CardImageCache(_directory.Path, new ModCatalogClient(new FakeHttpClientFactory(new HttpClient(_server))));
    }

    public void Dispose() =>
        _directory.Dispose();

    [Fact]
    public async Task DownloadsACardImageOnceAndGivesItsFile()
    {
        Mod mod = CreateMod(revision: 1, hasCardImage: true);

        string firstPath = await _cache.GetAsync(Api, mod, TestContext.Current.CancellationToken);
        string secondPath = await _cache.GetAsync(Api, mod, TestContext.Current.CancellationToken);

        Assert.Equal(firstPath, secondPath);
        Assert.Equal(CardImageFile, await File.ReadAllBytesAsync(firstPath, TestContext.Current.CancellationToken));
        Assert.StartsWith(Path.GetFullPath(_directory.Path), Path.GetFullPath(firstPath));
        Assert.Equal([$"/mods/{mod.Id}/card-image"], _server.GetRequestedPaths());
    }

    [Fact]
    public async Task AModWithoutACardImageGetsItsWholePreview()
    {
        Mod mod = CreateMod(revision: 1, hasCardImage: false);

        string path = await _cache.GetAsync(Api, mod, TestContext.Current.CancellationToken);

        Assert.Equal(PreviewFile, await File.ReadAllBytesAsync(path, TestContext.Current.CancellationToken));
        Assert.Equal([$"/mods/{mod.Id}/preview"], _server.GetRequestedPaths());
    }

    [Theory]
    [InlineData("image/png", ".png")]
    [InlineData("image/jpeg", ".jpg")]
    [InlineData("image/webp", ".webp")]
    public async Task TheFileIsNamedAfterTheImagesType(string contentType, string extension)
    {
        _server.ContentType = contentType;

        string path = await _cache.GetAsync(Api, CreateMod(revision: 1, hasCardImage: true), TestContext.Current.CancellationToken);

        Assert.Equal(extension, Path.GetExtension(path));
    }

    [Fact]
    public async Task ANewRevisionIsDownloadedAgain()
    {
        Mod mod = CreateMod(revision: 1, hasCardImage: true);
        string firstPath = await _cache.GetAsync(Api, mod, TestContext.Current.CancellationToken);

        mod.Revision = 2;
        string secondPath = await _cache.GetAsync(Api, mod, TestContext.Current.CancellationToken);

        Assert.NotEqual(firstPath, secondPath);
        Assert.Equal(2, _server.GetRequestedPaths().Count);
    }

    [Fact]
    public async Task ImagesAskedForAtOnceAreDownloadedOnce()
    {
        Mod mod = CreateMod(revision: 1, hasCardImage: true);
        _server.HoldAnswers();

        Task<string>[] gets = [.. Enumerable.Range(0, 5).Select(_ => _cache.GetAsync(Api, mod, TestContext.Current.CancellationToken))];
        _server.ReleaseAnswers();
        string[] paths = await Task.WhenAll(gets);

        Assert.Single(paths.Distinct());
        Assert.Single(_server.GetRequestedPaths());
    }

    [Fact]
    public async Task AFailedDownloadLeavesNoFileAndIsTriedAgain()
    {
        Mod mod = CreateMod(revision: 1, hasCardImage: true);
        _server.FailWith = HttpStatusCode.InternalServerError;

        await Assert.ThrowsAsync<HttpRequestException>(() => _cache.GetAsync(Api, mod, TestContext.Current.CancellationToken));

        Assert.Empty(Directory.EnumerateFiles(_directory.Path));

        _server.FailWith = null;
        string path = await _cache.GetAsync(Api, mod, TestContext.Current.CancellationToken);

        Assert.Equal(CardImageFile, await File.ReadAllBytesAsync(path, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task KeepsOnlyTheImagesOfTheModsInTheLibrary()
    {
        Mod kept = CreateMod(revision: 2, hasCardImage: true);
        Mod changed = CreateMod(revision: 1, hasCardImage: true);
        Mod removed = CreateMod(revision: 1, hasCardImage: false);
        string keptPath = await _cache.GetAsync(Api, kept, TestContext.Current.CancellationToken);
        string olderRevisionPath = await _cache.GetAsync(Api, changed, TestContext.Current.CancellationToken);
        string removedPath = await _cache.GetAsync(Api, removed, TestContext.Current.CancellationToken);

        changed.Revision = 2;
        _cache.DeleteAllBut([kept, changed]);

        Assert.True(File.Exists(keptPath));
        Assert.False(File.Exists(olderRevisionPath));
        Assert.False(File.Exists(removedPath));
    }

    [Fact]
    public async Task KeepsNothingOfAModWhosePreviewWasRemoved()
    {
        Mod mod = CreateMod(revision: 1, hasCardImage: true);
        string path = await _cache.GetAsync(Api, mod, TestContext.Current.CancellationToken);

        mod.HasPreviewImage = false;
        mod.HasCardImage = false;
        _cache.DeleteAllBut([mod]);

        Assert.False(File.Exists(path));
    }

    [Fact]
    public async Task AModWithoutAPreviewHasNoImageToGet()
    {
        Mod mod = CreateMod(revision: 1, hasCardImage: false);
        mod.HasPreviewImage = false;

        await Assert.ThrowsAsync<ArgumentException>(() => _cache.GetAsync(Api, mod, TestContext.Current.CancellationToken));
    }

    private static Mod CreateMod(long revision, bool hasCardImage) =>
        new Mod { Id = Guid.NewGuid(), Revision = revision, HasPreviewImage = true, HasCardImage = hasCardImage };

    // Plays the mod server: answers a card image or a preview by the request's path, and records the paths asked for.
    private sealed class ImageServer : HttpMessageHandler
    {
        private readonly Lock _lock = new Lock();
        private readonly List<string> _requestedPaths = [];
        private TaskCompletionSource _answersReleased = CreateReleased();

        public string ContentType { get; set; } = "image/png";

        public HttpStatusCode? FailWith { get; set; }

        public void HoldAnswers() =>
            _answersReleased = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        public void ReleaseAnswers() =>
            _answersReleased.TrySetResult();

        public List<string> GetRequestedPaths()
        {
            lock (_lock)
                return _requestedPaths.ToList();
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string path = request.RequestUri!.AbsolutePath;
            lock (_lock)
                _requestedPaths.Add(path);

            await _answersReleased.Task.WaitAsync(cancellationToken);

            if (FailWith is HttpStatusCode failure)
                return new HttpResponseMessage(failure);

            ByteArrayContent content = new ByteArrayContent(path.EndsWith("/card-image", StringComparison.Ordinal) ? CardImageFile : PreviewFile);
            content.Headers.ContentType = new MediaTypeHeaderValue(ContentType);

            return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
        }

        private static TaskCompletionSource CreateReleased()
        {
            TaskCompletionSource released = new TaskCompletionSource();
            released.SetResult();
            return released;
        }
    }
}
