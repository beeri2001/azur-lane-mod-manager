namespace AzurLaneModManager.ApiSearch.Identity;

/// <summary>
/// What an address answered when asked whether it is the Api.
/// </summary>
public enum ApiIdentityAnswer
{
    #region The Api

    Api = 10,

    #endregion

    #region Not the Api

    /// <summary>
    /// Something answered, but not like the Api (another program, or an error).
    /// </summary>
    OtherProgram = 20,

    /// <summary>
    /// No HTTP answer in time: nothing listens there, the device is off, or a firewall is in the way.
    /// </summary>
    NoAnswer = 21

    #endregion
}
