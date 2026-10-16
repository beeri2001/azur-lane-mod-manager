namespace AzurLaneModManager.Api.Edits;

/// <summary>
/// A request an edit cannot accept (an unknown mod, a file that was not announced, a name that is taken, ...), with the
/// HTTP status to answer with.
/// </summary>
public sealed class ModEditException : Exception
{
    public int StatusCode { get; }

    public ModEditException(int statusCode, string message) : base(message)
    {
        StatusCode = statusCode;
    }

    /// <summary>
    /// The answer to send for this failure.
    /// </summary>
    public IResult ToResult() =>
        TypedResults.Problem(Message, statusCode: StatusCode);
}
