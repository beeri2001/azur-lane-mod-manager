using System.Globalization;
using AzurLaneModManager.ApiContract.LibraryStorage;
using AzurLaneModManager.Settings;

namespace AzurLaneModManager.DesktopApp.ApiIntegration.Storage;

/// <summary>
/// What the space on the mod server's disk means for the user: when it is almost full, and whether an upload fits.
/// A disk whose space is not known never counts as full, and takes any upload.
/// The mod server only reports the space; below how much free the disk is almost full is the user's setting (<see cref="Setting.DiskAlmostFullGigabytes"/>).
/// </summary>
public sealed class DiskSpaceRules
{
    /// <summary>
    /// What an upload must leave free on the disk, so it never fills the disk to the last byte (<see cref="UploadSpaceRule.KeptFreeBytes"/>).
    /// </summary>
    public const long KeptFreeBytes = UploadSpaceRule.KeptFreeBytes;

    /// <summary>
    /// Below how many gigabytes free the disk is almost full while the user has not set it.
    /// </summary>
    public const int DefaultAlmostFullGigabytes = 5;

    private const long Gigabyte = 1024L * 1024 * 1024;

    private readonly ISettingsStore _settingsStore;
    private readonly UploadSpaceRule _uploadSpaceRule;

    /// <summary>
    /// Below how many gigabytes free the disk is almost full; 0 means it never is.
    /// A saved value that is not a whole number of 0 or more counts as not set.
    /// </summary>
    public int AlmostFullGigabytes
    {
        get
        {
            string? saved = _settingsStore.Read(Setting.DiskAlmostFullGigabytes);
            bool isValid = int.TryParse(saved, NumberStyles.None, CultureInfo.InvariantCulture, out int gigabytes);
            return isValid ? gigabytes : DefaultAlmostFullGigabytes;
        }
    }

    public DiskSpaceRules(ISettingsStore settingsStore, UploadSpaceRule uploadSpaceRule)
    {
        _settingsStore = settingsStore;
        _uploadSpaceRule = uploadSpaceRule;
    }

    /// <summary>
    /// Whether the disk is almost full: less than <see cref="AlmostFullGigabytes"/> free.
    /// </summary>
    public bool IsAlmostFull(DiskSpaceInfo diskSpace) =>
        diskSpace.FreeBytes is long freeBytes && freeBytes < AlmostFullGigabytes * Gigabyte;

    /// <summary>
    /// Save <paramref name="gigabytes"/> as the threshold below which the disk is almost full.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="gigabytes"/> is negative.</exception>
    public void SetAlmostFullGigabytes(int gigabytes)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(gigabytes);
        _settingsStore.Write(Setting.DiskAlmostFullGigabytes, gigabytes.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>
    /// Whether an upload of <paramref name="neededBytes"/> fits on the disk with <see cref="KeptFreeBytes"/> still free afterwards, by the rule every app that uploads
    ///  shares (<see cref="UploadSpaceRule"/>).
    /// </summary>
    public bool HasRoomFor(long neededBytes, DiskSpaceInfo diskSpace) =>
        _uploadSpaceRule.HasRoomFor(neededBytes, diskSpace);
}
