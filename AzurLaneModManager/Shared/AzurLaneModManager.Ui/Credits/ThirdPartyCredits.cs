namespace AzurLaneModManager.Ui.Credits;

/// <summary>
/// The works of others the apps credit, as listed in the repository's Docs/Credits/README.md.
/// A work added there is added here too, with its licence file, and to the list of each app that uses it.
/// </summary>
public static class ThirdPartyCredits
{
    public static readonly ThirdPartyCredit Lucide =
        new ThirdPartyCredit("Lucide", "1.53.0", CreditUse.Icons, "ISC", new Uri("https://lucide.dev"), "lucide-LICENSE.txt");

    public static readonly ThirdPartyCredit ShizukuApi =
        new ThirdPartyCredit("Shizuku API", "13.1.5", CreditUse.GameFileAccess, "MIT", new Uri("https://github.com/RikkaApps/Shizuku-API"), "shizuku-api-LICENSE.txt");

    /// <summary>
    /// What the mobile app uses: the icons, and Shizuku for the game's files.
    /// </summary>
    public static readonly IReadOnlyList<ThirdPartyCredit> MobileApp = new ThirdPartyCredit[] { Lucide, ShizukuApi };

    /// <summary>
    /// What the desktop app uses: the icons only.
    /// </summary>
    public static readonly IReadOnlyList<ThirdPartyCredit> DesktopApp = new ThirdPartyCredit[] { Lucide };
}
