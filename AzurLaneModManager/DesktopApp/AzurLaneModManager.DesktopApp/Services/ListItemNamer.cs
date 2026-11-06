using AzurLaneModManager.Ui.ViewModels;
using Microsoft.Maui.Controls.Platform;
using Microsoft.UI.Xaml.Controls;
using AutomationProperties = Microsoft.UI.Xaml.Automation.AutomationProperties;
using Binding = Microsoft.UI.Xaml.Data.Binding;
using BindingMode = Microsoft.UI.Xaml.Data.BindingMode;
using PropertyPath = Microsoft.UI.Xaml.PropertyPath;

namespace AzurLaneModManager.DesktopApp.Services;

/// <summary>
/// Gives a list's items a name for screen readers.
/// Windows names a list item after its content, which in a MAUI list is the wrapper around the item's view model, so every item was read as that wrapper's type.
/// An item whose view model is an <see cref="INamedListItem"/> is read by its name, which follows a rename.
/// </summary>
public sealed class ListItemNamer
{
    /// <summary>
    /// Name the items of <paramref name="list"/> from now on.
    /// Enabling it again for the same list changes nothing.
    /// </summary>
    public void Enable(ListViewBase list)
    {
        list.ContainerContentChanging -= NameItem;
        list.ContainerContentChanging += NameItem;
    }

    // A container is prepared for an item, new or recycled from another one.
    private void NameItem(ListViewBase sender, ContainerContentChangingEventArgs eventArgs)
    {
        if (eventArgs.InRecycleQueue)
            return;

        if (eventArgs.Item is not ItemTemplateContext context || context.Item is not INamedListItem item)
            return;

        Binding binding = new Binding
        {
            Source = item,
            Path = new PropertyPath(nameof(INamedListItem.Name)),
            Mode = BindingMode.OneWay
        };
        eventArgs.ItemContainer.SetBinding(AutomationProperties.NameProperty, binding);
    }
}
