using System.Text.RegularExpressions;

namespace AzurLaneModManager.AzurLaneFiles;

/// <summary>
/// Reads the game's bundle names (see the importer design, "Bundle names"): a bundle's name is a ship code, maybe a skin, and then endings for the parts of one skin.
/// Bundles with the same base name belong to one skin, whose painting key the base name is.
/// A picture of the gallery has a thumbnail named after it (<see cref="GetGalleryPictureName"/>).
/// </summary>
public sealed partial class BundleNameParser
{
    /// <summary>
    /// The bundle name with the part endings removed from its end, repeatedly: "zengkehaijunshangjiang_2_n_rw_hx_tex" gives "zengkehaijunshangjiang_2",
    ///  "aersasi_bj1_tex" gives "aersasi".
    /// Endings that are skins of their own, such as "_h" or "_alter", stay.
    /// </summary>
    public string GetBaseName(string bundleName)
    {
        string baseName = bundleName;
        Match partEnding = PartEndingPattern().Match(baseName);

        while (partEnding.Success && partEnding.Index > 0)
        {
            baseName = baseName[..partEnding.Index];
            partEnding = PartEndingPattern().Match(baseName);
        }

        return baseName;
    }

    /// <summary>
    /// The name of the gallery picture (<see cref="AzurLaneFileConstants.BundleDirectories.Gallery"/>) a bundle of the gallery belongs to: a thumbnail's without its
    ///  "_t" ("bg_17_t" gives "bg_17"), any other bundle's its own name.
    /// A name that is only that ending stays.
    /// </summary>
    public string GetGalleryPictureName(string bundleName)
    {
        string thumbnailSuffix = AzurLaneFileConstants.GallerySuffixes.Thumbnail;
        bool isThumbnail = bundleName.Length > thumbnailSuffix.Length && bundleName.EndsWith(thumbnailSuffix, StringComparison.OrdinalIgnoreCase);

        return isThumbnail ? bundleName[..^thumbnailSuffix.Length] : bundleName;
    }

    /// <summary>
    /// Whether the bundle is a background layer of a painting, going by its name: "aersasi_bj1_tex" or "aersasi_n_bj_tex".
    /// </summary>
    public bool IsBackgroundLayer(string bundleName) =>
        BackgroundLayerPattern().IsMatch(bundleName);

    [GeneratedRegex(@"_bj\d*(_n|_rw|_hx)*_tex$", RegexOptions.IgnoreCase)]
    private static partial Regex BackgroundLayerPattern();

    // The endings for the parts of one skin, as seen in the game's bundle names:
    // _n       a variant of the painting (probably the one without background; not confirmed)
    // _tex     the painting's texture, next to the bundle that holds its layout
    // _rw      a variant of the painting (meaning not confirmed)
    // _hx      the censored version ("hexie"), used by some servers
    // _bj      a background layer; _bj1, _bj2, ... when there are several
    // _res     resources of an animated (spine) painting
    // _shophx  the censored version shown in the shop
    // _asmr    goes with the skin it follows, although the game lists it as a skin with a painting key of its own -mesh    the mesh of a painting
    [GeneratedRegex(@"(_n|_tex|_rw|_hx|_bj\d*|_res|_shophx|_asmr|-mesh)$", RegexOptions.IgnoreCase)]
    private static partial Regex PartEndingPattern();
}
