namespace AzurLaneModManager.Ui.Credits;

/// <summary>
/// What the apps use a credited work for; the view model turns it into text.
/// </summary>
public enum CreditUse
{
    #region Both apps

    /// <summary>
    /// The icons.
    /// </summary>
    Icons = 10,

    #endregion

    #region The mobile app

    /// <summary>
    /// Reaching Azur Lane's files on the phone.
    /// </summary>
    GameFileAccess = 20

    #endregion
}
