using System.Diagnostics.CodeAnalysis;
using AzurLaneModManager.ApiContract.Discovery;

namespace AzurLaneModManager.ApiSearch.Addresses;

/// <summary>
/// Reads an address of the Api typed in by the user, for networks where the apps cannot find it by themselves: "192.168.1.20", "192.168.1.20:36363",
///  "raspberrypi.local" or "http://192.168.1.20:36363".
/// </summary>
public sealed class ApiAddressParser
{
    private const string SchemeSeparator = "://";

    /// <summary>
    /// The Api's base address for the typed <paramref name="address"/>: http only, and on
    /// <see cref="ApiDiscovery.DefaultPort"/> when no port is typed.
    /// Returns whether the text is such an address.
    /// </summary>
    public bool TryParse(string address, [NotNullWhen(true)] out Uri? baseUri)
    {
        baseUri = null;

        string text = address.Trim();
        if (text.Length == 0)
            return false;

        if (!text.Contains(SchemeSeparator))
            text = $"{Uri.UriSchemeHttp}{SchemeSeparator}{text}";

        if (!Uri.TryCreate(text, UriKind.Absolute, out Uri? parsed) || parsed.Scheme != Uri.UriSchemeHttp)
            return false;

        // Without a typed port the default one is used (an http address would otherwise mean port 80).
        // Uri does not say whether a port was typed, so the part between the scheme and the path is read: after the user name and password (before an "@"), and after an
        //  IPv6 address's closing bracket.
        string authority = text[(text.IndexOf(SchemeSeparator, StringComparison.Ordinal) + SchemeSeparator.Length)..];
        int pathStart = authority.IndexOfAny(['/', '?', '#']);
        if (pathStart >= 0)
            authority = authority[..pathStart];

        string hostAndPort = authority[(authority.LastIndexOf('@') + 1)..];
        string afterHost = hostAndPort[(hostAndPort.LastIndexOf(']') + 1)..];
        int portStart = afterHost.IndexOf(':');
        // A colon without a number after it ("raspberrypi.local:") is no port either.
        bool hasPort = portStart >= 0 && portStart < afterHost.Length - 1;
        baseUri = new UriBuilder(Uri.UriSchemeHttp, parsed.Host, hasPort ? parsed.Port : ApiDiscovery.DefaultPort).Uri;

        return true;
    }
}
