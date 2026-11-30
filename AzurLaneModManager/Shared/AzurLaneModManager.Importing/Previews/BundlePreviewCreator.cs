using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Bundles.Paintings;
using AzurLaneModManager.Bundles.Pictures;
using AzurLaneModManager.Importing.Building;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Previews;

namespace AzurLaneModManager.Importing.Previews;

/// <summary>
/// Creates a preview from a mod's bundles, for a mod without one (user, 2026-10-22).
/// Tried in this order: the whole painting (the plain one, "x" before "x_n" or "x_hx", of those the first by name), when the mod brings all its layers; the largest
///  painting layer the mod brings, alone, a background only when it brings no other; the dock card; the background of a loading or login screen, else the gallery's
///  copy of a loading screen.
/// Live2D and Spine textures are sprite sheets, no picture of the skin, so a mod with only those gets none.
/// </summary>
public sealed class BundlePreviewCreator
{
    private readonly UnityPaintingReader _paintingReader;
    private readonly UnityPaintingComposer _composer;
    private readonly UnityTextureReader _textureReader;
    private readonly BundleNameParser _bundleNameParser;

    public BundlePreviewCreator(UnityPaintingReader paintingReader, UnityPaintingComposer composer, UnityTextureReader textureReader, BundleNameParser bundleNameParser)
    {
        _paintingReader = paintingReader;
        _composer = composer;
        _textureReader = textureReader;
        _bundleNameParser = bundleNameParser;
    }

    /// <summary>
    /// The preview the mod's <paramref name="files"/> (placed where their bundles say) give, or null when they give none.
    /// The files are read again for it; one that cannot be read is passed over.
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public BundlePreview? Create(IReadOnlyList<ProposedFile> files, CancellationToken cancellationToken)
    {
        IEnumerable<string> pathQuery =
            from file in files
            select file.SourcePath;

        IEnumerable<ProposedFile> paintingQuery =
            from file in files
            where file.GameDirectory == AzurLaneFileConstants.BundleDirectories.Painting
            where !IsLayer(file)
            select file;

        IEnumerable<ProposedFile> layerQuery =
            from file in files
            where file.GameDirectory == AzurLaneFileConstants.BundleDirectories.Painting
            where IsLayer(file)
            select file;

        List<string> paths = pathQuery.ToList();
        List<ProposedFile> paintings = paintingQuery.ToList();
        List<ProposedFile> layers = layerQuery.ToList();
        paintings.Sort(ComparePaintings);

        cancellationToken.ThrowIfCancellationRequested();
        if (paintings.Count > 0)
        {
            UnityPaintingReading reading = _paintingReader.Read(paintings[0].SourcePath, paths);
            if (reading.Painting is not null)
                return new BundlePreview(_composer.Compose(reading.Painting), BundlePreviewSource.WholePainting);
        }

        IEnumerable<ProposedFile> otherLayerQuery =
            from layer in layers
            where !_bundleNameParser.IsBackgroundLayer(layer.FileName)
            select layer;

        List<ProposedFile> otherLayers = otherLayerQuery.ToList();
        UnityPainting? largestLayer = ReadLargestLayer(otherLayers, cancellationToken) ?? ReadLargestLayer(layers, cancellationToken);
        if (largestLayer is not null)
            return new BundlePreview(_composer.Compose(largestLayer), BundlePreviewSource.PaintingLayer);

        cancellationToken.ThrowIfCancellationRequested();
        UnityPicture? dockCard = ReadFirstPicture(files, AzurLaneFileConstants.BundleDirectories.ShipyardIcon);
        if (dockCard is not null)
            return new BundlePreview(dockCard, BundlePreviewSource.DockCard);

        cancellationToken.ThrowIfCancellationRequested();
        UnityPicture? background = ReadFirstPicture(files, AzurLaneFileConstants.BundleDirectories.LoadingBackgrounds)
            ?? ReadFirstPicture(files, AzurLaneFileConstants.BundleDirectories.Gallery);
        return background is null ? null : new BundlePreview(background, BundlePreviewSource.LoadingBackground);
    }

    private static bool IsLayer(ProposedFile file) =>
        file.FileName.EndsWith(ImportingConstants.PaintingBundleSuffixes.Layer, StringComparison.OrdinalIgnoreCase);

    // The plain painting (its name its own base name) first, then by name.
    private int ComparePaintings(ProposedFile first, ProposedFile second)
    {
        int byPlainness = IsPlain(second).CompareTo(IsPlain(first));
        return byPlainness != 0 ? byPlainness : string.CompareOrdinal(first.FileName, second.FileName);

        bool IsPlain(ProposedFile file) =>
            _bundleNameParser.GetBaseName(file.FileName) == file.FileName;
    }

    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    private UnityPainting? ReadLargestLayer(IReadOnlyList<ProposedFile> layers, CancellationToken cancellationToken)
    {
        UnityPainting? largest = null;
        foreach (ProposedFile layer in layers)
        {
            cancellationToken.ThrowIfCancellationRequested();
            UnityPainting? painting = _paintingReader.ReadLayer(layer.SourcePath).Painting;
            if (painting is not null && (largest is null || painting.Width * painting.Height > largest.Width * largest.Height))
                largest = painting;
        }

        return largest;
    }

    // The picture of the first file in the game directory, by name, that has one.
    private UnityPicture? ReadFirstPicture(IReadOnlyList<ProposedFile> files, string gameDirectory)
    {
        IEnumerable<ProposedFile> query =
            from file in files
            where file.GameDirectory == gameDirectory
            select file;

        List<ProposedFile> candidates = ImportPlanBuilder.SortFiles(query);

        foreach (ProposedFile candidate in candidates)
        {
            UnityPicture? picture = _textureReader.ReadLargest(candidate.SourcePath);
            if (picture is not null)
                return picture;
        }

        return null;
    }
}
