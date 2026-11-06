using AssetsTools.NET;
using AssetsTools.NET.Extra;
using AzurLaneModManager.Bundles.Identity;

namespace AzurLaneModManager.Bundles.Pictures;

/// <summary>
/// Reads the picture of a bundle that holds one as it is, such as a dock card (shipyardicon) or a loading screen's background (loadingbg): its largest texture,
///  decoded from whatever format the game stores it in.
/// </summary>
public sealed class UnityTextureReader
{
    private readonly UnityBundleSignatureChecker _signatureChecker;

    public UnityTextureReader(UnityBundleSignatureChecker signatureChecker)
    {
        _signatureChecker = signatureChecker;
    }

    /// <summary>
    /// The largest texture of the bundle at <paramref name="path"/>, top row first; null when the file is not a bundle, holds no texture, or cannot be read.
    /// Nothing is thrown for the file's content.
    /// </summary>
    public UnityPicture? ReadLargest(string path)
    {
        if (_signatureChecker.Check(path) != UnityBundleCheck.Bundle)
            return null;

        try
        {
            using UnityBundleFile bundle = UnityBundleFile.Factory.Open(path);
            IReadOnlyList<(long PathId, AssetTypeValueField Fields)> textures = bundle.GetObjects(AssetClassID.Texture2D);
            if (textures.Count == 0)
                return null;

            (long pathId, _) = textures.MaxBy(texture => (long)texture.Fields["m_Width"].AsInt * texture.Fields["m_Height"].AsInt);
            return bundle.ReadTexture(pathId);
        }
        // The library throws whatever its parsing runs into on a bundle that is cut short or changed by hand, and the file comes from the user: any failure means there is
        //  no picture to be had from it.
        catch (Exception)
        {
            return null;
        }
    }
}
