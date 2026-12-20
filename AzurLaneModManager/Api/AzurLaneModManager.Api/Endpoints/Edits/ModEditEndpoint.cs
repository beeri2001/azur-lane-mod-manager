using AzurLaneModManager.Api.Edits;

namespace AzurLaneModManager.Api.Endpoints.Edits;

/// <summary>
/// An endpoint that hands a request to <see cref="ModEditService"/>, and answers a refused one with the HTTP status for its reason.
/// </summary>
public abstract class ModEditEndpoint : ApiEndpoint
{
    private const string MissingPathsKey = "missing";
    private const string GroupOverlapsKey = "groupOverlaps";

    private static readonly IReadOnlyDictionary<ModEditRefusal, int> StatusCodesByRefusal = new Dictionary<ModEditRefusal, int>
    {
        [ModEditRefusal.MissingName] = StatusCodes.Status400BadRequest,
        [ModEditRefusal.MissingCategory] = StatusCodes.Status400BadRequest,
        [ModEditRefusal.UnknownImageChange] = StatusCodes.Status400BadRequest,
        [ModEditRefusal.PlacementOutOfLimits] = StatusCodes.Status400BadRequest,
        [ModEditRefusal.CardImageWithoutPreview] = StatusCodes.Status400BadRequest,
        [ModEditRefusal.NoFiles] = StatusCodes.Status400BadRequest,
        [ModEditRefusal.InvalidPath] = StatusCodes.Status400BadRequest,
        [ModEditRefusal.AnnouncedTwice] = StatusCodes.Status400BadRequest,
        [ModEditRefusal.ContradictoryPaths] = StatusCodes.Status400BadRequest,
        [ModEditRefusal.NotInMod] = StatusCodes.Status400BadRequest,
        [ModEditRefusal.NotAnnounced] = StatusCodes.Status400BadRequest,
        [ModEditRefusal.InvalidImage] = StatusCodes.Status400BadRequest,
        [ModEditRefusal.ModNotFound] = StatusCodes.Status404NotFound,
        [ModEditRefusal.NotEdited] = StatusCodes.Status404NotFound,
        [ModEditRefusal.AlreadyEdited] = StatusCodes.Status409Conflict,
        [ModEditRefusal.Busy] = StatusCodes.Status409Conflict,
        [ModEditRefusal.FileArriving] = StatusCodes.Status409Conflict,
        [ModEditRefusal.Incomplete] = StatusCodes.Status409Conflict,
        [ModEditRefusal.FilesInUse] = StatusCodes.Status409Conflict,
        [ModEditRefusal.NameTaken] = StatusCodes.Status409Conflict,
        [ModEditRefusal.DirectoryTaken] = StatusCodes.Status409Conflict,
        [ModEditRefusal.OverlapsInGroup] = StatusCodes.Status409Conflict
    };

    /// <summary>
    /// The answer to a refused request: the status for its reason, without a text (clients go by the status).
    /// What is missing (<see cref="ModEditException.MissingPaths"/>) is a list named "missing", when something is.
    /// The mods that would have to leave a group (<see cref="ModEditException.GroupOverlaps"/>) are a list named "groupOverlaps", when there are any.
    /// </summary>
    protected static IResult Refuse(ModEditException exception)
    {
        int statusCode = StatusCodesByRefusal[exception.Refusal];
        Dictionary<string, object?> extensions = [];
        if (exception.MissingPaths.Count > 0)
            extensions[MissingPathsKey] = exception.MissingPaths;

        if (exception.GroupOverlaps.Count > 0)
            extensions[GroupOverlapsKey] = exception.GroupOverlaps;

        return TypedResults.Problem(statusCode: statusCode, extensions: extensions);
    }
}
