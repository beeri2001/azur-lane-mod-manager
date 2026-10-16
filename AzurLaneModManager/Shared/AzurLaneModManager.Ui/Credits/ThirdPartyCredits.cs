namespace AzurLaneModManager.Ui.Credits;

/// <summary>
/// The works of others the apps credit, as listed in the repository's Docs/Credits/README.md. A work added there is
/// added here too, with its licence file.
/// </summary>
public static class ThirdPartyCredits
{
    public static readonly IReadOnlyList<ThirdPartyCredit> All =
    [
        new ThirdPartyCredit("Lucide", "1.53.0", CreditUse.Icons, "ISC", new Uri("https://lucide.dev"), "lucide-LICENSE.txt"),
        new ThirdPartyCredit("Shizuku API", "13.1.5", CreditUse.GameFileAccess, "MIT", new Uri("https://github.com/RikkaApps/Shizuku-API"), "shizuku-api-LICENSE.txt")
    ];
}
