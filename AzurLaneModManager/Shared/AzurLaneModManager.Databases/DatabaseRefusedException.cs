namespace AzurLaneModManager.Databases;

/// <summary>
/// A database file was left as it is, because opening it could cost what it holds (see <see cref="Refusal"/>).
/// It stays refused until the file changes, so every later open fails the same way.
/// </summary>
public sealed class DatabaseRefusedException : Exception
{
    public DatabaseRefusal Refusal { get; }

    public DatabaseRefusedException(DatabaseRefusal refusal, string message) : base(message)
    {
        Refusal = refusal;
    }
}
