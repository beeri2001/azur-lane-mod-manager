using AzurLaneModManager.Bundles.Pictures;


namespace AzurLaneModManager.Importing.Models.Previews;

/// <summary>
/// A preview created from a mod's bundles, for a mod without one, and what it shows.
/// </summary>
public sealed class BundlePreview
{
    public UnityPicture Picture { get; }

    public BundlePreviewSource Source { get; }

    public BundlePreview(UnityPicture picture, BundlePreviewSource source)
    {
        Picture = picture;
        Source = source;
    }
}
