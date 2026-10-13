namespace AzurLaneModManager.MobileApp.Views;

/// <summary>
/// A label whose text the user can select and copy, with Android's own text selection. A plain <see cref="Label"/>
/// cannot be selected; the app's start-up tells the label handler to allow it for this type.
/// </summary>
public sealed class SelectableLabel : Label
{
}
