namespace AzurLaneModManager.Mods.Groups;

/// <summary>
/// An app's own copy of the Api's mod groups: what the app shows until it reads the Api again.
/// </summary>
public interface IModGroupCache
{
    /// <summary>
    /// Every group with its members, as of the last <see cref="ReplaceGroupsAsync"/>.
    /// </summary>
    Task<IReadOnlyList<ModGroup>> GetGroupsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Make the copy the same as <paramref name="groups"/>, the Api's groups.
    /// A copy that only holds mods the app has leaves out the members it does not have.
    /// </summary>
    Task ReplaceGroupsAsync(IReadOnlyList<ModGroup> groups, CancellationToken cancellationToken = default);
}
