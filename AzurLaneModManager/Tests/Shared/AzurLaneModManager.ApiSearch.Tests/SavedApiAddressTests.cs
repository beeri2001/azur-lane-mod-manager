using System.Net;
using System.Net.Sockets;
using System.Text;
using AzurLaneModManager.ApiContract;
using AzurLaneModManager.ApiSearch.Addresses;
using AzurLaneModManager.ApiSearch.Identity;
using AzurLaneModManager.Settings;
using AzurLaneModManager.Tests.Support;

namespace AzurLaneModManager.ApiSearch.Tests;

public sealed class SavedApiAddressTests : IDisposable
{
    private readonly InMemorySettingsStore _settingsStore = new InMemorySettingsStore();
    private readonly HttpClient _httpClient = new HttpClient();
    private readonly SavedApiAddress _savedAddress;

    public SavedApiAddressTests()
    {
        _savedAddress = new SavedApiAddress(_settingsStore, new ApiAddressParser(), new ApiIdentityChecker(new FakeHttpClientFactory(_httpClient)));
    }

    public void Dispose() =>
        _httpClient.Dispose();

    [Theory]
    [InlineData("http://raspberrypi.local:80/")]
    [InlineData("http://raspberrypi.local:36363/")]
    [InlineData("http://raspberrypi.local:6000/")]
    public void KnowsTheSavedAddressOnItsOwnPort(string saved)
    {
        _settingsStore.Write(Setting.ApiAddress, saved);

        Assert.True(_savedAddress.IsSaved(new Uri(saved)));
        Assert.False(_savedAddress.IsSaved(new Uri("http://raspberrypi.local:7000/")));
    }

    // A typed address that answers like the Api is remembered with its port written out, and counts as the saved address afterwards.
    // (A test cannot listen on port 80; the IsSaved tests read a saved port 80 back.)
    [Fact]
    public async Task RemembersATypedAddressWithItsPort()
    {
        using TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        Task answering = AnswerOnceLikeTheApiAsync(listener);

        Uri? baseUri = await _savedAddress.TryUseAsync($"127.0.0.1:{port}", ApiIdentityChecker.DefaultTimeout);
        await answering;

        Assert.Equal(new Uri($"http://127.0.0.1:{port}/"), baseUri);
        Assert.Equal($"http://127.0.0.1:{port}/", _settingsStore.Read(Setting.ApiAddress));
        Assert.True(_savedAddress.IsSaved(new Uri($"http://127.0.0.1:{port}/")));
    }

    // The dialog shows the saved address as typed, without the scheme and the slash it is saved with.
    [Theory]
    [InlineData("http://raspberrypi.local:36363/", "raspberrypi.local:36363")]
    [InlineData("http://192.168.1.20:6000/", "192.168.1.20:6000")]
    public void ShowsTheSavedAddressAsTyped(string saved, string shown)
    {
        _settingsStore.Write(Setting.ApiAddress, saved);

        Assert.Equal(shown, _savedAddress.SavedForTyping);
    }

    [Fact]
    public void ShowsNothingToTypeWithoutASavedAddress() =>
        Assert.Null(_savedAddress.SavedForTyping);

    // Forgetting the address leaves the apps to search by themselves again.
    [Fact]
    public void ForgetsTheSavedAddress()
    {
        _settingsStore.Write(Setting.ApiAddress, "http://raspberrypi.local:36363/");

        _savedAddress.Forget();

        Assert.Null(_settingsStore.Read(Setting.ApiAddress));
        Assert.Null(_savedAddress.SavedBaseUri);
        Assert.False(_savedAddress.IsSaved(new Uri("http://raspberrypi.local:36363/")));
    }

    // Takes one connection, reads the request up to the empty line that ends it, and answers like the Api.
    private static async Task AnswerOnceLikeTheApiAsync(TcpListener listener)
    {
        using TcpClient client = await listener.AcceptTcpClientAsync(TestContext.Current.CancellationToken);
        NetworkStream stream = client.GetStream();
        using StreamReader requestReader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
        while (!string.IsNullOrEmpty(await requestReader.ReadLineAsync(TestContext.Current.CancellationToken)))
        {
        }

        string body = AppIdentity.Name;
        string response = $"HTTP/1.1 200 OK\r\nContent-Type: text/plain\r\nContent-Length: {Encoding.UTF8.GetByteCount(body)}\r\nConnection: close\r\n\r\n{body}";
        await stream.WriteAsync(Encoding.UTF8.GetBytes(response), TestContext.Current.CancellationToken);
    }
}
