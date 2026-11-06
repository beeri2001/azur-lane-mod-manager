using System.Reflection;

namespace AzurLaneModManager.Ui.Credits;

/// <summary>
/// A work of others the apps use and credit: its name, version, what it is used for, its licence, and the licence's full text, which is embedded from the
///  repository's Docs/Credits directory.
/// </summary>
public sealed class ThirdPartyCredit
{
    private const string LicenceResourcePrefix = "Credits.";

    private readonly string _licenceFileName;

    /// <summary>
    /// The work's own name, for example "Lucide".
    /// </summary>
    public string Name { get; }

    public string Version { get; }

    public CreditUse Use { get; }

    /// <summary>
    /// The licence's short name as the work gives it, for example "ISC" or "MIT".
    /// </summary>
    public string LicenceName { get; }

    public Uri ProjectUri { get; }

    /// <param name="name">The work's own name, for example "Lucide".</param>
    /// <param name="version">The version the apps use.</param>
    /// <param name="use">What the apps use it for.</param>
    /// <param name="licenceName">The licence's short name as the work gives it, for example "ISC".</param>
    /// <param name="projectUri">The work's website.</param>
    /// <param name="licenceFileName">The licence file's name in Docs/Credits, for example "lucide-LICENSE.txt".</param>
    public ThirdPartyCredit(string name, string version, CreditUse use, string licenceName, Uri projectUri, string licenceFileName)
    {
        Name = name;
        Version = version;
        Use = use;
        LicenceName = licenceName;
        ProjectUri = projectUri;
        _licenceFileName = licenceFileName;
    }

    /// <summary>
    /// The licence's full text, as it is in the work's licence file.
    /// </summary>
    /// <exception cref="InvalidOperationException">The licence file is not embedded in this assembly.</exception>
    public string ReadLicenceText()
    {
        string resourceName = LicenceResourcePrefix + _licenceFileName;
        using Stream stream = typeof(ThirdPartyCredit).Assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException($"The licence file '{_licenceFileName}' is not embedded.");
        using StreamReader reader = new StreamReader(stream);

        return reader.ReadToEnd().Trim();
    }
}
