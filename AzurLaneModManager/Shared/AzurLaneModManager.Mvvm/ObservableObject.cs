using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace AzurLaneModManager.Mvvm;

/// <summary>
/// Something a page binds to: it tells the page which of its properties changed.
/// </summary>
public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <returns>Whether the value changed (and <see cref="PropertyChanged"/> was raised).</returns>
    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    protected void OnPropertyChanged(string? propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
