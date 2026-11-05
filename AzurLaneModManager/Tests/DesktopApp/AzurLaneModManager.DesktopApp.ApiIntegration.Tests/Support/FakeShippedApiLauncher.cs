using AzurLaneModManager.DesktopApp.ApiIntegration.Launching;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Tests.Support;

/// <summary>
/// The shipped Api: missing, there but never answering, or one that starts answering on a port of this PC.
/// </summary>
public sealed class FakeShippedApiLauncher : IShippedApiLauncher, IAsyncDisposable
{
    private readonly bool _isShipped;
    private readonly int? _portToAnswerOn;
    private Task<IdentityServer>? _startingServer;

    public int StartCount { get; private set; }

    private FakeShippedApiLauncher(bool isShipped, int? portToAnswerOn)
    {
        _isShipped = isShipped;
        _portToAnswerOn = portToAnswerOn;
    }

    public bool TryStart()
    {
        StartCount++;

        if (_portToAnswerOn is int port)
            _startingServer = IdentityServer.Factory.StartApiAsync(port);

        return _isShipped;
    }

    public async ValueTask DisposeAsync()
    {
        if (_startingServer is null)
            return;

        try
        {
            await (await _startingServer).DisposeAsync();
        }
        catch (IOException)
        {
            // The server could not take its port, which the test already failed on: that failure is the one to show, not
            // this one.
        }
    }

    public static class Factory
    {
        public static FakeShippedApiLauncher Missing() =>
            new FakeShippedApiLauncher(isShipped: false, portToAnswerOn: null);

        public static FakeShippedApiLauncher NeverAnswering() =>
            new FakeShippedApiLauncher(isShipped: true, portToAnswerOn: null);

        public static FakeShippedApiLauncher AnsweringOn(int port) =>
            new FakeShippedApiLauncher(isShipped: true, portToAnswerOn: port);
    }
}
