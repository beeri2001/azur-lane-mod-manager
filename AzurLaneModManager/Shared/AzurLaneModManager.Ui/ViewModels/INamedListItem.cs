namespace AzurLaneModManager.Ui.ViewModels;

/// <summary>
/// An item of a list that a screen reader reads by its name.
/// </summary>
public interface INamedListItem
{
    /// <summary>
    /// The item's name; a change tells the list through <see cref="System.ComponentModel.INotifyPropertyChanged"/>.
    /// </summary>
    string Name { get; }
}
