namespace AzurLaneModManager.Api.Tray;

/// <summary>
/// Lets one program at a time through, per Windows session: the one that enters holds a named mutex until it disposes the
/// gate (or ends). The tray program uses it so that starting it again, by the desktop app or by hand, does nothing while
/// one already runs.
/// </summary>
public sealed class SingleInstanceGate : IDisposable
{
    /// <summary>
    /// The name of the tray program's gate.
    /// </summary>
    public const string TrayProgramName = @"Local\AzurLaneModManager.Api.Tray";

    private readonly Mutex _mutex;

    private SingleInstanceGate(Mutex mutex)
    {
        _mutex = mutex;
    }

    public void Dispose()
    {
        _mutex.ReleaseMutex();
        _mutex.Dispose();
    }

    /// <summary>
    /// Enters gates.
    /// </summary>
    public static class Factory
    {
        /// <summary>
        /// Enter the gate named <paramref name="name"/>, or get null when another program (or another gate in this one)
        /// holds it.
        /// </summary>
        /// <param name="name">The mutex's name; "Local\" at the start makes it one per Windows session.</param>
        public static SingleInstanceGate? TryEnter(string name)
        {
            // Only a newly created mutex is owned: an existing one means the gate is taken, even by this same thread.
            Mutex mutex = new Mutex(initiallyOwned: true, name, out bool createdNew);
            if (createdNew)
                return new SingleInstanceGate(mutex);

            mutex.Dispose();

            return null;
        }
    }
}
