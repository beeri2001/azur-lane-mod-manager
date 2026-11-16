namespace AzurLaneModManager.Api.FetchableResources.Tests;

/// <summary>
/// A fetchable resource whose content is plain text: "invalid" is not this resource, "too new" is too new for it, "failing" makes it fail as an unusable database
///  would, and any other text is stored when it differs from what is held.
/// Signals each content it is given.
/// </summary>
public sealed class FakeResource : IFetchableResource
{
    public const string InvalidContent = "invalid";
    public const string TooNewContent = "too new";
    public const string FailingContent = "failing";

    private readonly TaskCompletionSource<string> _firstContent = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);

    public FakeResource(string fileName)
    {
        FileName = fileName;
    }

    public string FileName { get; }

    public string? HeldContent { get; private set; }

    public int ApplyCount { get; private set; }

    /// <summary>
    /// Completes with the first content the resource is given.
    /// </summary>
    public Task<string> FirstContent => _firstContent.Task;

    public Task<string> GetVersionAsync(CancellationToken cancellationToken) =>
        Task.FromResult(HeldContent ?? string.Empty);

    public async Task<bool> ApplyAsync(Stream content, CancellationToken cancellationToken)
    {
        using StreamReader reader = new StreamReader(content);
        string text = await reader.ReadToEndAsync(cancellationToken);
        ApplyCount++;
        _firstContent.TrySetResult(text);

        if (text == InvalidContent)
            throw new InvalidDataException("The test's content is not valid.");
        if (text == TooNewContent)
            throw new FetchableResourceTooNewException(FileName);
        if (text == FailingContent)
            throw new IOException("The test's database cannot be used.");
        if (text == HeldContent)
            return false;

        HeldContent = text;

        return true;
    }
}
