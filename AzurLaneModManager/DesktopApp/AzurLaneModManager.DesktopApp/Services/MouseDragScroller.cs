using System.Runtime.CompilerServices;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

namespace AzurLaneModManager.DesktopApp.Services;

/// <summary>
/// Lets the mouse scroll a view by dragging, as a finger does on a touch screen: press the left button and pull the content along.
/// The drag starts only once the pointer moved a few pixels, so a click still clicks, and a drag never ends in a click on what it started on.
/// The scroll bars and the mouse wheel work as before.
/// </summary>
public sealed class MouseDragScroller
{
    // How far the pointer moves with the button down before it drags instead of clicks, in pixels.
    private const double DragThreshold = 6;

    private readonly ConditionalWeakTable<UIElement, Drag> _dragsByElement = new ConditionalWeakTable<UIElement, Drag>();

    /// <summary>
    /// Let the mouse drag the content of <paramref name="element"/>: a <see cref="ScrollViewer"/>, or a view that holds one (a list).
    /// Enabling it again for the same element changes nothing.
    /// </summary>
    public void Enable(UIElement element)
    {
        if (_dragsByElement.TryGetValue(element, out _))
            return;

        _dragsByElement.Add(element, new Drag(element));
    }

    // One element's drag: where it started, and whether the pointer moved far enough to drag yet.
    private sealed class Drag
    {
        private readonly UIElement _element;
        private ScrollViewer? _scrollViewer;
        private uint? _pointerId;
        private Windows.Foundation.Point _startPosition;
        private double _startHorizontalOffset;
        private double _startVerticalOffset;
        private bool _isDragging;

        public Drag(UIElement element)
        {
            _element = element;

            // Also the events the element's items marked as handled: a press on a card is a press on the list too.
            _element.AddHandler(UIElement.PointerPressedEvent, new PointerEventHandler(OnPointerPressed), true);
            _element.AddHandler(UIElement.PointerMovedEvent, new PointerEventHandler(OnPointerMoved), true);
            _element.AddHandler(UIElement.PointerReleasedEvent, new PointerEventHandler(OnPointerReleased), true);
            _element.AddHandler(UIElement.PointerCaptureLostEvent, new PointerEventHandler(OnPointerCaptureLost), true);
        }

        private void OnPointerPressed(object sender, PointerRoutedEventArgs eventArgs)
        {
            if (eventArgs.Pointer.PointerDeviceType != PointerDeviceType.Mouse)
                return;

            PointerPoint point = eventArgs.GetCurrentPoint(_element);
            if (!point.Properties.IsLeftButtonPressed || IsInScrollBar(eventArgs.OriginalSource as DependencyObject))
                return;

            // The list's scroll viewer is part of its template, which is only there once the list is shown.
            _scrollViewer ??= FindScrollViewer(_element);
            if (_scrollViewer is null)
                return;

            _pointerId = eventArgs.Pointer.PointerId;
            _startPosition = point.Position;
            _startHorizontalOffset = _scrollViewer.HorizontalOffset;
            _startVerticalOffset = _scrollViewer.VerticalOffset;
            _isDragging = false;
        }

        private void OnPointerMoved(object sender, PointerRoutedEventArgs eventArgs)
        {
            if (_scrollViewer is null || _pointerId != eventArgs.Pointer.PointerId)
                return;

            // The button was let go where the element did not see it, outside the window.
            PointerPoint point = eventArgs.GetCurrentPoint(_element);
            if (!point.Properties.IsLeftButtonPressed)
            {
                EndDrag();
                return;
            }

            double horizontalDistance = point.Position.X - _startPosition.X;
            double verticalDistance = point.Position.Y - _startPosition.Y;
            if (!_isDragging)
            {
                if (Math.Abs(horizontalDistance) < DragThreshold && Math.Abs(verticalDistance) < DragThreshold)
                    return;

                // With the pointer captured, the item it was pressed on never sees it let go, so it is not clicked.
                _isDragging = _element.CapturePointer(eventArgs.Pointer);
                if (!_isDragging)
                    return;
            }

            _scrollViewer.ChangeView(_startHorizontalOffset - horizontalDistance, _startVerticalOffset - verticalDistance, null, true);
            eventArgs.Handled = true;
        }

        private void OnPointerReleased(object sender, PointerRoutedEventArgs eventArgs)
        {
            if (_pointerId != eventArgs.Pointer.PointerId)
                return;

            if (_isDragging)
            {
                eventArgs.Handled = true;
                _element.ReleasePointerCapture(eventArgs.Pointer);
            }

            EndDrag();
        }

        private void OnPointerCaptureLost(object sender, PointerRoutedEventArgs eventArgs)
        {
            if (_pointerId == eventArgs.Pointer.PointerId)
                EndDrag();
        }

        private void EndDrag()
        {
            _pointerId = null;
            _isDragging = false;
        }

        // The first scroll viewer in the element's visual tree, the element itself included.
        private static ScrollViewer? FindScrollViewer(DependencyObject root)
        {
            Queue<DependencyObject> pending = new Queue<DependencyObject>();
            pending.Enqueue(root);
            while (pending.Count > 0)
            {
                DependencyObject current = pending.Dequeue();
                if (current is ScrollViewer scrollViewer)
                    return scrollViewer;

                int childCount = VisualTreeHelper.GetChildrenCount(current);
                for (int index = 0; index < childCount; index++)
                    pending.Enqueue(VisualTreeHelper.GetChild(current, index));
            }

            return null;
        }

        private static bool IsInScrollBar(DependencyObject? source)
        {
            for (DependencyObject? current = source; current is not null; current = VisualTreeHelper.GetParent(current))
            {
                if (current is ScrollBar)
                    return true;
            }

            return false;
        }
    }
}
