using AzurLaneModManager.AzurLaneFiles;
using AzurLaneModManager.Bundles.Paintings;
using AzurLaneModManager.Bundles.Pictures;
using AzurLaneModManager.Bundles.Screens;
using AzurLaneModManager.Importing.Building;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Previews;

namespace AzurLaneModManager.Importing.Previews;

/// <summary>
/// Creates a preview from a mod's bundles, for a mod without one (user, 2026-10-22).
/// Tried in this order, the first that gives a picture wins.
/// First the whole painting (the plain one, "x" before "x_n" or "x_hx", of those the first by name), when the mod brings all its layers.
/// Then the painting the mod's own layout puts together from the layers it brings, the others left out, and then the same with a reference layout (both user,
///  2026-12-01).
/// Then the largest painting layer the mod brings, alone: a character layer first (the plain painting's before its variants, user, 2026-12-01), a background only
///  when it brings no other.
/// Last the dock card, and then the background of a loading or login screen, else the gallery's copy of a loading screen, else a faction loading screen as the game
///  shows it (<see cref="UnityScreenReader"/>).
/// Of the mod's own layouts, the one with the most of its layers in the mod is drawn, the plain one first on a tie.
/// The reference layouts are the game's own layout files the phone sends with modded layers, which are no part of a mod: of those with the base name of one of the
///  mod's layers, the one with the most of its layers in the mod is drawn, the plain one first on a tie.
/// A painting is drawn with the skin's face bundle the mod brings, which fills the layout's face piece when the piece's own picture is not among the files
///  (<see cref="UnityPaintingReader"/>): the face bundle with the layout's name, else the one with its base name, as a layout without background ("_n") has none of its own.
/// Live2D and Spine textures are sprite sheets, no picture of the skin, so a mod with only those gets none.
/// </summary>
public sealed class BundlePreviewCreator
{
    // The screen size the game lays its UI out for, as large as a faction loading screen's background.
    private const float ScreenWidth = 1920;
    private const float ScreenHeight = 1080;

    private readonly UnityPaintingReader _paintingReader;
    private readonly UnityPaintingComposer _composer;
    private readonly UnityTextureReader _textureReader;
    private readonly UnityScreenReader _screenReader;
    private readonly BundleNameParser _bundleNameParser;

    public BundlePreviewCreator(
        UnityPaintingReader paintingReader,
        UnityPaintingComposer composer,
        UnityTextureReader textureReader,
        UnityScreenReader screenReader,
        BundleNameParser bundleNameParser)
    {
        _paintingReader = paintingReader;
        _composer = composer;
        _textureReader = textureReader;
        _screenReader = screenReader;
        _bundleNameParser = bundleNameParser;
    }

    /// <summary>
    /// The preview the mod's <paramref name="files"/> (placed where their bundles say) give, or null when they give none.
    /// The files are read again for it; one that cannot be read is passed over.
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public BundlePreview? Create(IReadOnlyList<ProposedFile> files, CancellationToken cancellationToken) =>
        Create(files, null, cancellationToken);

    /// <summary>
    /// The preview the mod's <paramref name="files"/> (placed where their bundles say) give, with the reference layouts in <paramref name="referenceDirectory"/> (the
    ///  game files' root of the reference files, with their AssetBundles directory; none when null), or null when they give none.
    /// The files are read again for it; one that cannot be read is passed over.
    /// </summary>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public BundlePreview? Create(IReadOnlyList<ProposedFile> files, string? referenceDirectory, CancellationToken cancellationToken)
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

        IEnumerable<ProposedFile> faceQuery =
            from file in files
            where file.GameDirectory == AzurLaneFileConstants.BundleDirectories.PaintingFace
            select file;

        List<string> paths = pathQuery.ToList();
        List<ProposedFile> paintings = paintingQuery.ToList();
        List<ProposedFile> layers = layerQuery.ToList();
        Dictionary<string, string> facePathsByName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (ProposedFile face in ImportPlanBuilder.SortFiles(faceQuery))
            facePathsByName.TryAdd(face.FileName, face.SourcePath);

        paintings.Sort(ComparePaintings);

        cancellationToken.ThrowIfCancellationRequested();
        if (paintings.Count > 0)
        {
            UnityPaintingReading reading = _paintingReader.Read(paintings[0].SourcePath, paths, FindFaceBundle(paintings[0].FileName, facePathsByName));
            if (reading.Painting is not null)
                return new BundlePreview(_composer.Compose(reading.Painting), BundlePreviewSource.WholePainting);
        }

        cancellationToken.ThrowIfCancellationRequested();
        IEnumerable<string> ownLayoutQuery =
            from painting in paintings
            select painting.SourcePath;

        UnityPainting? presentLayers = ReadMostLayersPainting(ownLayoutQuery, paths, facePathsByName);
        if (presentLayers is not null)
            return new BundlePreview(_composer.Compose(presentLayers), BundlePreviewSource.PresentLayers);

        cancellationToken.ThrowIfCancellationRequested();
        if (referenceDirectory is not null && layers.Count > 0)
        {
            UnityPainting? referencePainting = ReadReferencePainting(referenceDirectory, layers, paths, facePathsByName);
            if (referencePainting is not null)
                return new BundlePreview(_composer.Compose(referencePainting), BundlePreviewSource.ReferencePainting);
        }

        IEnumerable<ProposedFile> characterLayerQuery =
            from layer in layers
            where _bundleNameParser.IsCharacterLayer(layer.FileName)
            where !_bundleNameParser.IsVariantLayer(layer.FileName)
            select layer;

        IEnumerable<ProposedFile> variantCharacterLayerQuery =
            from layer in layers
            where _bundleNameParser.IsCharacterLayer(layer.FileName)
            where _bundleNameParser.IsVariantLayer(layer.FileName)
            select layer;

        IEnumerable<ProposedFile> otherLayerQuery =
            from layer in layers
            where !_bundleNameParser.IsBackgroundLayer(layer.FileName)
            select layer;

        List<ProposedFile> characterLayers = characterLayerQuery.ToList();
        List<ProposedFile> variantCharacterLayers = variantCharacterLayerQuery.ToList();
        List<ProposedFile> otherLayers = otherLayerQuery.ToList();
        UnityPainting? largestLayer = ReadLargestLayer(characterLayers, cancellationToken)
            ?? ReadLargestLayer(variantCharacterLayers, cancellationToken)
            ?? ReadLargestLayer(otherLayers, cancellationToken)
            ?? ReadLargestLayer(layers, cancellationToken);
        if (largestLayer is not null)
            return new BundlePreview(_composer.Compose(largestLayer), BundlePreviewSource.PaintingLayer);

        cancellationToken.ThrowIfCancellationRequested();
        UnityPicture? dockCard = ReadFirstPicture(files, AzurLaneFileConstants.BundleDirectories.ShipyardIcon);
        if (dockCard is not null)
            return new BundlePreview(dockCard, BundlePreviewSource.DockCard);

        cancellationToken.ThrowIfCancellationRequested();
        UnityPicture? background = ReadFirstPicture(files, AzurLaneFileConstants.BundleDirectories.LoadingBackgrounds)
            ?? ReadFirstPicture(files, AzurLaneFileConstants.BundleDirectories.Gallery);
        if (background is not null)
            return new BundlePreview(background, BundlePreviewSource.LoadingBackground);

        cancellationToken.ThrowIfCancellationRequested();
        UnityPainting? screen = ReadFirstScreen(files, AzurLaneFileConstants.BundleDirectories.FactionLoadingScreens);
        return screen is null ? null : new BundlePreview(_composer.Compose(screen), BundlePreviewSource.FactionLoadingScreen);
    }

    private static bool IsLayer(ProposedFile file) =>
        IsLayerName(file.FileName);

    private static bool IsLayerName(string fileName) =>
        fileName.EndsWith(ImportingConstants.PaintingBundleSuffixes.Layer, StringComparison.OrdinalIgnoreCase);

    private int ComparePaintings(ProposedFile first, ProposedFile second) =>
        ComparePaintingNames(first.FileName, second.FileName);

    // The plain painting (its name its own base name) first, then by name.
    private int ComparePaintingNames(string first, string second)
    {
        int byPlainness = IsPlain(second).CompareTo(IsPlain(first));
        return byPlainness != 0 ? byPlainness : string.CompareOrdinal(first, second);

        bool IsPlain(string name) =>
            _bundleNameParser.GetBaseName(name) == name;
    }

    // The painting of the reference layout with the most of the mod's layers, drawn without those it does not bring; null when no reference layout of the layers'
    //  base names uses one of them.
    private UnityPainting? ReadReferencePainting(
        string referenceDirectory,
        IReadOnlyList<ProposedFile> layers,
        IReadOnlyList<string> paths,
        IReadOnlyDictionary<string, string> facePathsByName)
    {
        string paintingDirectory = Path.Combine(referenceDirectory, AzurLaneFileConstants.AssetBundlesDirectory, AzurLaneFileConstants.BundleDirectories.Painting);
        if (!Directory.Exists(paintingDirectory))
            return null;

        IEnumerable<string> baseNameQuery =
            from layer in layers
            select _bundleNameParser.GetBaseName(layer.FileName);

        HashSet<string> baseNames = baseNameQuery.ToHashSet(StringComparer.OrdinalIgnoreCase);

        IEnumerable<string> layoutQuery =
            from path in Directory.EnumerateFiles(paintingDirectory)
            let name = Path.GetFileName(path)
            where !IsLayerName(name)
            where baseNames.Contains(_bundleNameParser.GetBaseName(name))
            select path;

        return ReadMostLayersPainting(layoutQuery, paths, facePathsByName);
    }

    // The painting of the layout with the most of its layers among the mod's files, drawn without those it does not bring; null when none uses one of them.
    private UnityPainting? ReadMostLayersPainting(IEnumerable<string> layoutPaths, IReadOnlyList<string> paths, IReadOnlyDictionary<string, string> facePathsByName)
    {
        IEnumerable<LayoutCandidate> candidateQuery =
            from path in layoutPaths
            let name = Path.GetFileName(path)
            let facePath = FindFaceBundle(name, facePathsByName)
            let layerCount = _paintingReader.CountPresentLayers(path, paths, facePath)
            where layerCount > 0
            select new LayoutCandidate(path, name, facePath, layerCount);

        List<LayoutCandidate> candidates = candidateQuery.ToList();
        candidates.Sort(CompareLayoutCandidates);

        foreach (LayoutCandidate candidate in candidates)
        {
            UnityPaintingReading reading = _paintingReader.ReadPresentLayers(candidate.Path, paths, candidate.FaceBundlePath);
            if (reading.Painting is not null)
                return reading.Painting;
        }

        return null;
    }

    // The mod's face bundle of the layout's name, else of its base name; null when it brings neither.
    private string? FindFaceBundle(string layoutName, IReadOnlyDictionary<string, string> facePathsByName) =>
        facePathsByName.GetValueOrDefault(layoutName) ?? facePathsByName.GetValueOrDefault(_bundleNameParser.GetBaseName(layoutName));

    // The most layers first, then as paintings.
    private int CompareLayoutCandidates(LayoutCandidate first, LayoutCandidate second)
    {
        int byLayerCount = second.LayerCount.CompareTo(first.LayerCount);
        return byLayerCount != 0 ? byLayerCount : ComparePaintingNames(first.Name, second.Name);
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

    // The screen of the first file in the game directory, by name, that has one, laid out on the screen the game lays its screens out for.
    private UnityPainting? ReadFirstScreen(IReadOnlyList<ProposedFile> files, string gameDirectory)
    {
        IEnumerable<ProposedFile> query =
            from file in files
            where file.GameDirectory == gameDirectory
            select file;

        List<ProposedFile> candidates = ImportPlanBuilder.SortFiles(query);

        foreach (ProposedFile candidate in candidates)
        {
            UnityPainting? screen = _screenReader.Read(candidate.SourcePath, ScreenWidth, ScreenHeight);
            if (screen is not null)
                return screen;
        }

        return null;
    }

    /// <summary>
    /// A layout file, the mod's own or a reference, the mod's face bundle for it, and how many of its layers the mod brings.
    /// </summary>
    private sealed class LayoutCandidate
    {
        internal string Path { get; }

        internal string Name { get; }

        internal string? FaceBundlePath { get; }

        internal int LayerCount { get; }

        internal LayoutCandidate(string path, string name, string? faceBundlePath, int layerCount)
        {
            Path = path;
            Name = name;
            FaceBundlePath = faceBundlePath;
            LayerCount = layerCount;
        }
    }
}
