namespace AzurLaneModManager.Api.Drafts;

/// <summary>
/// A request the draft cannot accept (an unknown draft, a file that was not announced, a name that is taken, ...), with the
/// HTTP status to answer with.
/// </summary>
public sealed class ModDraftException : Exception
{
    public int StatusCode { get; }

    public ModDraftException(int statusCode, string message) : base(message)
    {
        StatusCode = statusCode;
    }

    /// <summary>
    /// The answer to send for this failure.
    /// </summary>
    public IResult ToResult() =>
        TypedResults.Problem(Message, statusCode: StatusCode);
}
