namespace AzurLaneModManager.Mods.Previews;

/// <summary>
/// Creates a mod's card image (see <see cref="Mod.HasCardImage"/>): the card's part of the preview, as <see cref="ModPreviewPlacement"/> places it, as a small
///  square image of its own.
/// </summary>
public interface ICardImageCreator
{
    /// <summary>
    /// The card image of the preview image file <paramref name="image"/>, placed as <paramref name="placement"/> says, as a PNG or a JPEG file; null when
    ///  <paramref name="image"/> is not an image that can be read.
    /// </summary>
    Task<byte[]?> CreateAsync(byte[] image, ModPreviewPlacement placement);
}
