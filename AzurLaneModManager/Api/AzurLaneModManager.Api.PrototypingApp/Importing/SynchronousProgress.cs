namespace AzurLaneModManager.Api.PrototypingApp.Importing;

/// <summary>
/// Hands each report straight to its handler, on the reporting thread. Unlike <see cref="Progress{T}"/>, which posts
/// reports to the thread pool in a console app, the reports arrive in order and before the reporting method returns.
/// </summary>
public sealed class SynchronousProgress<T> : IProgress<T>
{
    private readonly Action<T> _handler;

    public SynchronousProgress(Action<T> handler)
    {
        _handler = handler;
    }

    public void Report(T value) =>
        _handler(value);
}
