using AzurLaneModManager.DesktopApp.Services;
using AzurLaneModManager.DesktopApp.Storage;
using AzurLaneModManager.Importing.Models.Planning;
using AzurLaneModManager.Importing.Models.Previews;
using AzurLaneModManager.Importing.Previews;
using AzurLaneModManager.Mvvm;

namespace AzurLaneModManager.DesktopApp.ViewModels.Import;

/// <summary>
/// The pictures of the shown import review's mods, created in the background: a preview from the bundles for each mod
/// that has none, and the small picture of every preview, found or created. The previews it created go when the review is
/// left without uploading them.
/// </summary>
public sealed class ReviewPictureCreator
{
    // Creating previews is processor-bound: one per two logical processors (about one per core). Each one at once holds a
    // decoded painting (about 150 MB); eight gave four times the speed of one at about 1.7 GB.
    private static readonly int PreviewsCreatedAtOnce = Math.Max(1, Environment.ProcessorCount / 2);

    private readonly BundlePreviewCreator _bundlePreviewCreator;
    private readonly CreatedPreviewStorage _createdPreviewStorage;
    private readonly ThumbnailCreator _thumbnailCreator;
    private readonly IErrorReporter _errorReporter;
    // The previews created from the bundles in the shown review, which go when it is left without uploading them.
    private readonly List<string> _createdPreviewPaths = [];
    // The shown review's mods: a preview created for a mod that left meanwhile goes.
    private readonly List<ReviewedModItem> _mods = [];
    // Counts the reviews started and left, so what is created in the background for an earlier one is dropped.
    private int _runNumber;
    // The review whose small pictures are being created, so showing the page again does not start them twice.
    private int _thumbnailRunNumber;
    // How large the page shows the small pictures (in pixels), once it has said; 0 before.
    private uint _thumbnailSize;

    /// <summary>
    /// Whether previews are still being created from the bundles.
    /// </summary>
    public bool IsCreatingPreviews { get; private set; }

    /// <summary>
    /// How many of the shown review's mods without a preview are done, counted as their results arrive.
    /// </summary>
    public int CreatedPreviewCount { get; private set; }

    /// <summary>
    /// How many of the shown review's mods had no preview; importing a directory again can add to those while they are
    /// being created.
    /// </summary>
    public int PreviewsToCreateCount { get; private set; }

    /// <summary>
    /// Raised when a preview is done (<see cref="CreatedPreviewCount"/>) and when the last one is
    /// (<see cref="IsCreatingPreviews"/>); not by the calls that start or leave a review.
    /// </summary>
    public event EventHandler? PreviewProgressChanged;

    public ReviewPictureCreator(
        BundlePreviewCreator bundlePreviewCreator,
        CreatedPreviewStorage createdPreviewStorage,
        ThumbnailCreator thumbnailCreator,
        IErrorReporter errorReporter)
    {
        _bundlePreviewCreator = bundlePreviewCreator;
        _createdPreviewStorage = createdPreviewStorage;
        _thumbnailCreator = thumbnailCreator;
        _errorReporter = errorReporter;
    }

    /// <summary>
    /// Leave the shown review, if any, and start creating the pictures of a new one's <paramref name="mods"/>: their
    /// previews now, their small pictures once the page asks (<see cref="StartThumbnails"/>).
    /// </summary>
    public void Start(IReadOnlyList<ReviewedModItem> mods, bool isUploadStarted)
    {
        Leave(isUploadStarted);
        _mods.AddRange(mods);
        StartPreviews(mods);
    }

    /// <summary>
    /// Start creating the pictures of <paramref name="newMods"/>, added to the shown review: their previews, and their
    /// small pictures when the page has asked for those already.
    /// </summary>
    public void Add(IReadOnlyList<ReviewedModItem> newMods)
    {
        int runNumber = _runNumber;
        _mods.AddRange(newMods);
        StartPreviews(newMods);

        uint size = _thumbnailSize;
        if (size > 0)
            Task.Run(() => CreateThumbnailsAsync(newMods, runNumber, size));
    }

    /// <summary>
    /// Take <paramref name="mod"/> out of the shown review: a preview created for it goes with it, and one still on its
    /// way goes when it arrives.
    /// </summary>
    public void Remove(ReviewedModItem mod)
    {
        _mods.Remove(mod);

        ProposedMod proposedMod = mod.Mod.ProposedMod;
        if (proposedMod.IsPreviewCreated && proposedMod.PreviewImagePath is string path)
        {
            _createdPreviewStorage.Delete(path);
            _createdPreviewPaths.Remove(path);
        }
    }

    /// <summary>
    /// Leave the shown review: what is still being created for it is dropped, and the previews created in it go, unless
    /// its mods were sent (<paramref name="isUploadStarted"/>): those go once uploaded, and a failed upload keeps its own.
    /// </summary>
    public void Leave(bool isUploadStarted)
    {
        _runNumber++;
        if (!isUploadStarted)
        {
            foreach (string path in _createdPreviewPaths)
                _createdPreviewStorage.Delete(path);
        }

        _createdPreviewPaths.Clear();
        _mods.Clear();
        IsCreatingPreviews = false;
        CreatedPreviewCount = 0;
        PreviewsToCreateCount = 0;
    }

    /// <summary>
    /// Create the small pictures of the shown review's previews in the background, as large as <paramref name="size"/>
    /// (in pixels), once per review.
    /// </summary>
    public void StartThumbnails(uint size)
    {
        if (_thumbnailRunNumber == _runNumber)
            return;

        int runNumber = _runNumber;
        List<ReviewedModItem> mods = [.. _mods];
        _thumbnailRunNumber = runNumber;
        _thumbnailSize = size;
        Task.Run(() => CreateThumbnailsAsync(mods, runNumber, size));
    }

    // Every picture of these mods is still to come: a found preview's small picture, or a preview created from the
    // bundles. The mods that need one created now count as still to do.
    private void StartPreviews(IReadOnlyList<ReviewedModItem> mods)
    {
        foreach (ReviewedModItem mod in mods)
            mod.IsPictureLoading = true;

        IEnumerable<ReviewedModItem> withoutPreviewQuery =
            from mod in mods
            where mod.Mod.ProposedMod.PreviewImagePath is null
            select mod;

        List<ReviewedModItem> modsWithoutPreview = withoutPreviewQuery.ToList();

        if (!IsCreatingPreviews)
        {
            CreatedPreviewCount = 0;
            PreviewsToCreateCount = 0;
        }

        PreviewsToCreateCount += modsWithoutPreview.Count;
        IsCreatingPreviews = PreviewsToCreateCount > 0;

        int runNumber = _runNumber;
        if (modsWithoutPreview.Count > 0)
            Task.Run(() => CreatePreviews(modsWithoutPreview, runNumber));
    }

    // A few at a time (PreviewsCreatedAtOnce). A mod whose files give no picture, or cannot be read, stays without one.
    // The results are counted as they arrive, in the order they arrive.
    private void CreatePreviews(IReadOnlyList<ReviewedModItem> mods, int runNumber)
    {
        ParallelOptions options = new ParallelOptions { MaxDegreeOfParallelism = PreviewsCreatedAtOnce };
        try
        {
            Parallel.ForEach(mods, options, CreateModPreview);
        }
        catch (Exception exception)
        {
            _errorReporter.Report(exception, "Creating previews from the mods' bundles");
            MainThread.BeginInvokeOnMainThread(() => FinishCreatingPreviews(runNumber));
        }

        void CreateModPreview(ReviewedModItem mod, ParallelLoopState loopState)
        {
            if (runNumber != _runNumber)
            {
                loopState.Stop();
                return;
            }

            string? path = CreatePreview(mod.Mod.ProposedMod);
            MainThread.BeginInvokeOnMainThread(() => ShowCreatedPreview(runNumber, mod, path));
        }
    }

    // The path of the preview created and written for the mod, or null when its files give none. The files come from the
    // user: whatever drawing one mod's painting runs into (a texture without pixels, a size too large to hold) leaves
    // only that mod without a preview.
    private string? CreatePreview(ProposedMod proposedMod)
    {
        try
        {
            BundlePreview? preview = _bundlePreviewCreator.Create(proposedMod.Files, CancellationToken.None);
            return preview is null ? null : _createdPreviewStorage.Write(proposedMod.Id, preview.Picture);
        }
        catch (Exception exception)
        {
            _errorReporter.Report(exception, "Creating a preview from a mod's bundles");
            return null;
        }
    }

    // The mod takes its created preview, unless importing its directory again removed it meanwhile, and the count moves
    // on.
    private void ShowCreatedPreview(int runNumber, ReviewedModItem mod, string? path)
    {
        if (runNumber != _runNumber || !IsCreatingPreviews)
        {
            if (path is not null)
                _createdPreviewStorage.Delete(path);

            return;
        }

        if (path is null)
        {
            mod.IsPictureLoading = false;
        }
        else if (!_mods.Contains(mod))
        {
            _createdPreviewStorage.Delete(path);
        }
        else
        {
            // It shows as loading until its small picture is there.
            mod.UseCreatedPreview(path);
            _createdPreviewPaths.Add(path);
            uint size = _thumbnailSize;
            if (size > 0)
                Task.Run(() => CreateThumbnailsAsync([mod], runNumber, size));
        }

        CreatedPreviewCount++;
        if (CreatedPreviewCount < PreviewsToCreateCount)
            PreviewProgressChanged?.Invoke(this, EventArgs.Empty);
        else
            FinishCreatingPreviews(runNumber);
    }

    // Once every mod is done, or something unexpected stopped the rest: the mods not reached stay without a preview.
    private void FinishCreatingPreviews(int runNumber)
    {
        if (runNumber != _runNumber)
            return;

        foreach (ReviewedModItem mod in _mods)
        {
            if (mod.Mod.ProposedMod.PreviewImagePath is null)
                mod.IsPictureLoading = false;
        }

        IsCreatingPreviews = false;
        PreviewProgressChanged?.Invoke(this, EventArgs.Empty);
    }

    // One after the other, so a large mod pack does not decode all its previews at once. A preview that cannot be read
    // leaves its mod without a picture.
    private async Task CreateThumbnailsAsync(IReadOnlyList<ReviewedModItem> mods, int runNumber, uint size)
    {
        try
        {
            foreach (ReviewedModItem mod in mods)
            {
                string? previewPath = mod.Mod.ProposedMod.PreviewImagePath;
                if (previewPath is null || runNumber != _runNumber)
                    continue;

                byte[]? thumbnail = await CreateThumbnailAsync(previewPath, size);
                MainThread.BeginInvokeOnMainThread(() => ShowThumbnail(mod, thumbnail));
            }
        }
        catch (Exception exception)
        {
            _errorReporter.Report(exception, "Creating the previews' small pictures");
            MainThread.BeginInvokeOnMainThread(StopLoadingPictures);
        }

        // Only those with a preview by now: the others are still waiting for theirs to be created.
        void StopLoadingPictures()
        {
            foreach (ReviewedModItem mod in mods)
            {
                if (mod.Mod.ProposedMod.PreviewImagePath is not null)
                    mod.IsPictureLoading = false;
            }
        }
    }

    // A preview, found or created, stops showing as loading once its small picture is there, or turns out to be
    // unreadable.
    private static void ShowThumbnail(ReviewedModItem mod, byte[]? thumbnail)
    {
        if (thumbnail is not null)
            mod.Thumbnail = ImageSource.FromStream(() => new MemoryStream(thumbnail));

        mod.IsPictureLoading = false;
    }

    private async Task<byte[]?> CreateThumbnailAsync(string previewPath, uint size)
    {
        try
        {
            return await _thumbnailCreator.CreateAsync(previewPath, size);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
