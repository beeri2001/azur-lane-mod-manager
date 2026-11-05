using AzurLaneModManager.Api.Drafts;

namespace AzurLaneModManager.Api.Endpoints.Drafts;

/// <summary>
/// An endpoint that hands a request to <see cref="ModDraftService"/>, and answers a refused one with the HTTP status for
/// its reason.
/// </summary>
public abstract class ModDraftEndpoint : ApiEndpoint
{
    private const string MissingPathsKey = "missing";

    private static readonly IReadOnlyDictionary<ModDraftRefusal, int> StatusCodesByRefusal = new Dictionary<ModDraftRefusal, int>
    {
        [ModDraftRefusal.MissingId] = StatusCodes.Status400BadRequest,
        [ModDraftRefusal.MissingName] = StatusCodes.Status400BadRequest,
        [ModDraftRefusal.MissingCategory] = StatusCodes.Status400BadRequest,
        [ModDraftRefusal.NoFiles] = StatusCodes.Status400BadRequest,
        [ModDraftRefusal.CardImageWithoutPreview] = StatusCodes.Status400BadRequest,
        [ModDraftRefusal.PlacementOutOfLimits] = StatusCodes.Status400BadRequest,
        [ModDraftRefusal.InvalidPath] = StatusCodes.Status400BadRequest,
        [ModDraftRefusal.AnnouncedTwice] = StatusCodes.Status400BadRequest,
        [ModDraftRefusal.NotAnnounced] = StatusCodes.Status400BadRequest,
        [ModDraftRefusal.InvalidImage] = StatusCodes.Status400BadRequest,
        [ModDraftRefusal.NotFound] = StatusCodes.Status404NotFound,
        [ModDraftRefusal.Busy] = StatusCodes.Status409Conflict,
        [ModDraftRefusal.FileArriving] = StatusCodes.Status409Conflict,
        [ModDraftRefusal.Incomplete] = StatusCodes.Status409Conflict,
        [ModDraftRefusal.MissingFromLibrary] = StatusCodes.Status409Conflict,
        [ModDraftRefusal.FilesInUse] = StatusCodes.Status409Conflict,
        [ModDraftRefusal.IdTaken] = StatusCodes.Status409Conflict,
        [ModDraftRefusal.NameTaken] = StatusCodes.Status409Conflict,
        [ModDraftRefusal.DirectoryTaken] = StatusCodes.Status409Conflict
    };

    /// <summary>
    /// The answer to a refused request: the status for its reason, without a text (clients go by the status), and what
    /// is missing (<see cref="ModDraftException.MissingPaths"/>) as a list named "missing" when something is.
    /// </summary>
    protected static IResult Refuse(ModDraftException exception)
    {
        int statusCode = StatusCodesByRefusal[exception.Refusal];
        if (exception.MissingPaths.Count == 0)
            return TypedResults.Problem(statusCode: statusCode);

        Dictionary<string, object?> extensions = new Dictionary<string, object?> { [MissingPathsKey] = exception.MissingPaths };

        return TypedResults.Problem(statusCode: statusCode, extensions: extensions);
    }
}
