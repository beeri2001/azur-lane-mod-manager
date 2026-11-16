using AzurLaneModManager.Mods.Directories;


namespace AzurLaneModManager.Api.Drafts;

/// <summary>
/// A request the draft cannot accept (an unknown draft, a file that was not announced, a name that is taken, ...), and why (<see cref="Refusal"/>).
/// </summary>
public sealed class ModDraftException : Exception
{
    public ModDraftRefusal Refusal { get; }

    /// <summary>
    /// For <see cref="ModDraftRefusal.Incomplete"/> and <see cref="ModDraftRefusal.MissingFromLibrary"/>: what is missing, as a file's game path, an unused file's
    ///  path, or the name of the preview or the card image (<see cref="ModDirectoryNames.PreviewFileName"/>, <see cref="ModDirectoryNames.CardImageFileName"/>).
    /// Empty for the other refusals.
    /// </summary>
    public IReadOnlyList<string> MissingPaths { get; }

    public ModDraftException(ModDraftRefusal refusal) : base($"The draft refused the request: {refusal}.")
    {
        Refusal = refusal;
        MissingPaths = [];
    }

    public ModDraftException(ModDraftRefusal refusal, Exception innerException) : base($"The draft refused the request: {refusal}.", innerException)
    {
        Refusal = refusal;
        MissingPaths = [];
    }

    public ModDraftException(ModDraftRefusal refusal, IReadOnlyList<string> missingPaths) : base($"The draft refused the request: {refusal}.")
    {
        Refusal = refusal;
        MissingPaths = missingPaths;
    }
}
