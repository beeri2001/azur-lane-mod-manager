namespace AzurLaneModManager.Ui.Credits;

/// <summary>
/// The works of others this app uses and credits (one of the lists in <see cref="ThirdPartyCredits"/>); each app
/// registers its own.
/// </summary>
public sealed class CreditedWorks
{
    public IReadOnlyList<ThirdPartyCredit> All { get; }

    public CreditedWorks(IReadOnlyList<ThirdPartyCredit> all)
    {
        All = all;
    }
}
