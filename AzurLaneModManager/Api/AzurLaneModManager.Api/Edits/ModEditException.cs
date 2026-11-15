using AzurLaneModManager.Mods.Directories;


namespace AzurLaneModManager.Api.Edits;

/// <summary>
/// A request an edit cannot accept (an unknown mod, a file that was not announced, a name that is taken, ...), and why (<see cref="Refusal"/>).
/// </summary>
public sealed class ModEditException : Exception
{
    public ModEditRefusal Refusal { get; }

    /// <summary>
    /// For <see cref="ModEditRefusal.Incomplete"/>: what has not arrived, as a file's game path, an unused file's path, or the name of the preview or the card image
    ///  (<see cref="ModDirectoryNames.PreviewFileName"/>, <see cref="ModDirectoryNames.CardImageFileName"/>).
    /// Empty for the other refusals.
    /// </summary>
    public IReadOnlyList<string> MissingPaths { get; }

    public ModEditException(ModEditRefusal refusal) : base($"The edit refused the request: {refusal}.")
    {
        Refusal = refusal;
        MissingPaths = [];
    }

    public ModEditException(ModEditRefusal refusal, Exception innerException) : base($"The edit refused the request: {refusal}.", innerException)
    {
        Refusal = refusal;
        MissingPaths = [];
    }

    public ModEditException(ModEditRefusal refusal, IReadOnlyList<string> missingPaths) : base($"The edit refused the request: {refusal}.")
    {
        Refusal = refusal;
        MissingPaths = missingPaths;
    }
}
