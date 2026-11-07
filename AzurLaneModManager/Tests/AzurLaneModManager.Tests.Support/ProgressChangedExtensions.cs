// In the progress feature's own namespace, so the tests that use progress changes have it without another using.
namespace AzurLaneModManager.Progress;

/// <summary>
/// What only the tests ask of a <see cref="ProgressChanged"/>, so the event itself has none of it.
/// </summary>
public static class ProgressChangedExtensions
{
    extension(ProgressChanged progressChanged)
    {
        /// <summary>
        /// The operation ended and is no longer listed by the <see cref="IProgressService"/>.
        /// </summary>
        public bool HasEnded => progressChanged.FinalSnapshot is not null;
    }
}
