using AzurLaneModManager.Importing.Models.Planning;

namespace AzurLaneModManager.Importing.Tests.Support;

/// <summary>
/// A proposed mod a test expects in a plan. Paths are relative to the tree's root, with /; the root itself is ".".
/// </summary>
internal sealed class ExpectedMod
{
    public required string Name { get; init; }

    public required string Category { get; init; }

    public string? SubCategory { get; init; }

    public IReadOnlyList<string> Tags { get; init; } = [];

    public string? Ship { get; init; }

    public required ModLayout Layout { get; init; }

    public required string Source { get; init; }

    public string? Preview { get; init; }

    public IReadOnlyList<ManualReviewReason> ManualReviewReasons { get; init; } = [];

    /// <summary>
    /// Each file's source path and target path (null when its game directory is unknown), in the plan's order.
    /// </summary>
    public required IReadOnlyList<(string Source, string? Target)> Files { get; init; }
}
