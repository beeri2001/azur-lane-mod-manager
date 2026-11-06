namespace AzurLaneModManager.Ui.Theme;

/// <summary>
/// What the user chose for the app's theme: follow the device's setting, or always light or dark.
/// Stored by name.
/// </summary>
public enum ThemeChoice
{
    #region Follow the device

    System = 10,

    #endregion

    #region Fixed

    Light = 20,
    Dark = 21

    #endregion
}
