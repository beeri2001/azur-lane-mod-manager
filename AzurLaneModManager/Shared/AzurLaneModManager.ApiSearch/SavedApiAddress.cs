using AzurLaneModManager.Settings;

namespace AzurLaneModManager.ApiSearch;

/// <summary>
/// The address of the Api the user typed in, for an Api the apps cannot find by themselves: checked before it is used,
/// and remembered once it answered like the Api.
/// </summary>
public sealed class SavedApiAddress
{
    private readonly ISettingsStore _settingsStore;
    private readonly ApiAddressParser _addressParser;
    private readonly ApiIdentityChecker _identityChecker;

    /// <summary>
    /// The address the user typed in last time, when there is one.
    /// </summary>
    public string? Saved => _settingsStore.Read(Setting.ApiAddress);

    public SavedApiAddress(ISettingsStore settingsStore, ApiAddressParser addressParser, ApiIdentityChecker identityChecker)
    {
        _settingsStore = settingsStore;
        _addressParser = addressParser;
        _identityChecker = identityChecker;
    }

    /// <summary>
    /// Whether <paramref name="baseUri"/> is the saved address, however a search reached it: an Api found there counts as
    /// the one the user typed in.
    /// </summary>
    public bool IsSaved(Uri baseUri) =>
        Saved is string saved && _addressParser.TryParse(saved, out Uri? savedUri) && savedUri == baseUri;

    /// <summary>
    /// The saved address, when there is one and it answers like the Api within <paramref name="timeout"/>; otherwise null.
    /// </summary>
    public async Task<Uri?> FindSavedApiAsync(TimeSpan timeout)
    {
        // Read like a typed address, so a value changed by hand that is not an http address is passed over.
        if (Saved is not string saved || !_addressParser.TryParse(saved, out Uri? baseUri))
            return null;

        return await _identityChecker.IsApiAsync(baseUri, timeout) ? baseUri : null;
    }

    /// <summary>
    /// Check a typed <paramref name="address"/> (for example "192.168.1.20" or "raspberrypi.local:5050"), and remember it
    /// when it answers like the Api within <paramref name="timeout"/>. Returns its base address then, otherwise null (not
    /// an address, or not the Api).
    /// </summary>
    public async Task<Uri?> TryUseAsync(string address, TimeSpan timeout)
    {
        if (!_addressParser.TryParse(address, out Uri? baseUri))
            return null;

        if (!await _identityChecker.IsApiAsync(baseUri, timeout))
            return null;

        // With the port always written out: Uri leaves out port 80 (http's own), which reading the address back would
        // then take as "no port typed" and so the Api's default port.
        _settingsStore.Write(Setting.ApiAddress, $"{Uri.UriSchemeHttp}://{baseUri.Host}:{baseUri.Port}/");

        return baseUri;
    }
}
