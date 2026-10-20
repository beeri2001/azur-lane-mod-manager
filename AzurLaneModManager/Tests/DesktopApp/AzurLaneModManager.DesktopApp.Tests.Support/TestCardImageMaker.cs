using AzurLaneModManager.Mods;

namespace AzurLaneModManager.DesktopApp.Tests.Support;

/// <summary>
/// Stands in for the desktop app's card image maker, which needs Windows' imaging: the card image is the preview itself
/// (a test preview is a tiny image already), or none when <see cref="MakesNone"/> says the preview cannot be read. It
/// keeps the placement it was asked for.
/// </summary>
public sealed class TestCardImageMaker : ICardImageMaker
{
    /// <summary>
    /// Whether to answer as for a preview that is not an image Windows can read.
    /// </summary>
    public bool MakesNone { get; set; }

    /// <summary>
    /// The placements it was asked to make card images for, in order.
    /// </summary>
    public List<ModPreviewPlacement> Placements { get; } = [];

    public Task<byte[]?> MakeAsync(byte[] image, ModPreviewPlacement placement)
    {
        Placements.Add(placement);

        return Task.FromResult(MakesNone ? null : image);
    }
}
