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

    public IReadOnlyList<int> ShipIds { get; init; } = [];

    public required ModLayout Layout { get; init; }

    public required string Source { get; init; }

    public string? Preview { get; init; }

    public IReadOnlyList<ManualReviewReason> ManualReviewReasons { get; init; } = [];

    /// <summary>
    /// Each file's source path and target path (null when its game directory is unknown), in the plan's order.
    /// </summary>
    public required IReadOnlyList<(string Source, string? Target)> Files { get; init; }

    /// <summary>
    /// The source paths of the files whose name or game directory says another game path than their bundle names, in the
    /// plan's order.
    /// </summary>
    public IReadOnlyList<string> NamedOtherwise { get; init; } = [];

    /// <summary>
    /// The source paths of the files left out of the mod because they cannot be its game files, in ordinal order.
    /// </summary>
    public IReadOnlyList<string> LeftOut { get; init; } = [];
}
