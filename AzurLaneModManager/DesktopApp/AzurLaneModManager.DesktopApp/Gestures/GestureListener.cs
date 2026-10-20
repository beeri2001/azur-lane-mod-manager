using System.Runtime.CompilerServices;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Input;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Windows.UI.Core;
// Windows.System has a DispatcherQueueTimer as well: the timer is the app SDK's, only the key names are Windows'.
using VirtualKey = Windows.System.VirtualKey;

namespace AzurLaneModManager.DesktopApp.Gestures;

/// <summary>
/// Makes the app's own gestures work on Windows, for every view that has them:
/// <see cref="ClickGestureRecognizer"/> gets the view's taps with the keys held down, and
/// <see cref="LongPressGestureRecognizer"/> a press that stays down for <see cref="HoldDuration"/> without moving more
/// than a few pixels. Letting go after such a hold is not a click, and while the press is held the window holds the
/// pointer, so a list the view is in does not start dragging. A press that moves (a drag that scrolls the list) or ends
/// sooner is a normal press. <see cref="PointerDragGestureRecognizer"/> gets the moves of a press on the view, which then
/// holds the pointer until it is let go, and <see cref="WheelGestureRecognizer"/> the mouse wheel's turns over it.
/// </summary>
public sealed class GestureListener
{
    // As long as Windows waits before a held finger counts as holding.
    private static readonly TimeSpan HoldDuration = TimeSpan.FromMilliseconds(500);

    // How far the pointer may move while held, in pixels: less than this, as the mouse must move this far before it
    // drags a list (MouseDragScroller), so a press either drags or holds.
    private const double MoveTolerance = 6;

    // What Windows reports for one notch of the mouse wheel.
    private const double WheelDeltaPerNotch = 120;

    private readonly ConditionalWeakTable<UIElement, ViewGestures> _gesturesByElement = new ConditionalWeakTable<UIElement, ViewGestures>();

    /// <summary>
    /// Listen on <paramref name="platformView"/>, the platform view of <paramref name="view"/>, for the gestures the view
    /// has. A view without any of them is left alone, and enabling it again for the same element changes nothing.
    /// </summary>
    public void Enable(IView view, object? platformView)
    {
        if (view is not View mauiView || platformView is not UIElement element)
            return;

        if (!mauiView.GestureRecognizers.Any(recognizer => recognizer is ClickGestureRecognizer or LongPressGestureRecognizer or PointerDragGestureRecognizer or WheelGestureRecognizer))
            return;

        if (_gesturesByElement.TryGetValue(element, out _))
            return;

        _gesturesByElement.Add(element, new ViewGestures(element, mauiView));
    }

    // One element's gestures: its clicks, and the press that may become a hold.
    private sealed class ViewGestures
    {
        private readonly UIElement _element;
        private readonly View _view;
        private readonly DispatcherQueueTimer _timer;
        private readonly PointerEventHandler _rootMovedHandler;
        private readonly PointerEventHandler _rootReleasedHandler;
        private readonly PointerEventHandler _rootCaptureLostHandler;
        private Pointer? _pointer;
        private UIElement? _root;
        private Windows.Foundation.Point _startPosition;
        private bool _isHeld;
        // Windows still taps the element when a held press is let go: that tap is not a click.
        private bool _skipsNextTap;
        // A drag over the element: the pointer it follows, and where it was last, in the element's own coordinates.
        private Pointer? _dragPointer;
        private Windows.Foundation.Point _lastDragPosition;

        public ViewGestures(UIElement element, View view)
        {
            _element = element;
            _view = view;

            _timer = element.DispatcherQueue.CreateTimer();
            _timer.Interval = HoldDuration;
            _timer.IsRepeating = false;
            _timer.Tick += OnTimerTick;
            _rootMovedHandler = new PointerEventHandler(OnRootPointerMoved);
            _rootReleasedHandler = new PointerEventHandler(OnRootPointerReleased);
            _rootCaptureLostHandler = new PointerEventHandler(OnRootPointerCaptureLost);

            // Also when something inside the element marked the press or the tap as handled.
            _element.AddHandler(UIElement.TappedEvent, new TappedEventHandler(OnTapped), true);
            _element.AddHandler(UIElement.DoubleTappedEvent, new DoubleTappedEventHandler(OnDoubleTapped), true);
            _element.AddHandler(UIElement.PointerPressedEvent, new PointerEventHandler(OnPointerPressed), true);
            _element.AddHandler(UIElement.PointerMovedEvent, new PointerEventHandler(OnPointerMoved), true);
            _element.AddHandler(UIElement.PointerReleasedEvent, new PointerEventHandler(OnPointerReleased), true);
            _element.AddHandler(UIElement.PointerCanceledEvent, new PointerEventHandler(OnPointerReleased), true);
            _element.AddHandler(UIElement.PointerCaptureLostEvent, new PointerEventHandler(OnPointerReleased), true);
            _element.AddHandler(UIElement.PointerWheelChangedEvent, new PointerEventHandler(OnPointerWheelChanged), true);
        }

        private void OnTapped(object sender, TappedRoutedEventArgs eventArgs) =>
            SendClicked();

        // Windows raises a quick second tap as a double tap instead: it is a click of its own, so clicking a card twice
        // quickly selects and deselects it.
        private void OnDoubleTapped(object sender, DoubleTappedRoutedEventArgs eventArgs) =>
            SendClicked();

        private void SendClicked()
        {
            if (_skipsNextTap)
            {
                _skipsNextTap = false;
                return;
            }

            bool isControlDown = IsKeyDown(VirtualKey.Control);
            bool isShiftDown = IsKeyDown(VirtualKey.Shift);
            foreach (ClickGestureRecognizer recognizer in FindRecognizers<ClickGestureRecognizer>())
                recognizer.SendClicked(isControlDown, isShiftDown);
        }

        // The rest of the press is followed at the window's root, which sees the pointer also when a list captured it to
        // drag, or when this listener captured it after the hold.
        private void OnPointerPressed(object sender, PointerRoutedEventArgs eventArgs)
        {
            _skipsNextTap = false;
            PointerPoint point = eventArgs.GetCurrentPoint(null);
            if (eventArgs.Pointer.PointerDeviceType == PointerDeviceType.Mouse && !point.Properties.IsLeftButtonPressed)
                return;

            if (FindRecognizers<PointerDragGestureRecognizer>().Count > 0)
                StartDrag(eventArgs);

            if (FindRecognizers<LongPressGestureRecognizer>().Count == 0)
                return;

            UIElement? root = _element.XamlRoot?.Content;
            if (root is null)
                return;

            EndPress();
            _pointer = eventArgs.Pointer;
            _root = root;
            _startPosition = point.Position;
            _root.AddHandler(UIElement.PointerMovedEvent, _rootMovedHandler, true);
            _root.AddHandler(UIElement.PointerReleasedEvent, _rootReleasedHandler, true);
            _root.AddHandler(UIElement.PointerCanceledEvent, _rootReleasedHandler, true);
            _root.AddHandler(UIElement.PointerCaptureLostEvent, _rootCaptureLostHandler, true);
            _timer.Start();
        }

        // The element holds the pointer while it is dragged over it, so the drag goes on outside its bounds.
        private void StartDrag(PointerRoutedEventArgs eventArgs)
        {
            _dragPointer = eventArgs.Pointer;
            _lastDragPosition = eventArgs.GetCurrentPoint(_element).Position;
            _element.CapturePointer(eventArgs.Pointer);
        }

        private void OnPointerMoved(object sender, PointerRoutedEventArgs eventArgs)
        {
            if (_dragPointer is null || eventArgs.Pointer.PointerId != _dragPointer.PointerId)
                return;

            Windows.Foundation.Point position = eventArgs.GetCurrentPoint(_element).Position;
            double width = _element.ActualSize.X;
            double height = _element.ActualSize.Y;
            if (width <= 0 || height <= 0)
                return;

            PointerDrag drag = new PointerDrag((position.X - _lastDragPosition.X) / width, (position.Y - _lastDragPosition.Y) / height);
            _lastDragPosition = position;
            foreach (PointerDragGestureRecognizer recognizer in FindRecognizers<PointerDragGestureRecognizer>())
                recognizer.SendDragged(drag);
        }

        private void OnPointerReleased(object sender, PointerRoutedEventArgs eventArgs)
        {
            if (_dragPointer is null || eventArgs.Pointer.PointerId != _dragPointer.PointerId)
                return;

            Pointer pointer = _dragPointer;
            _dragPointer = null;
            _element.ReleasePointerCapture(pointer);
        }

        private void OnPointerWheelChanged(object sender, PointerRoutedEventArgs eventArgs)
        {
            List<WheelGestureRecognizer> recognizers = FindRecognizers<WheelGestureRecognizer>();
            if (recognizers.Count == 0)
                return;

            // A sideways scroll (a touchpad, a tilted wheel) is not a turn of the wheel.
            PointerPointProperties properties = eventArgs.GetCurrentPoint(_element).Properties;
            if (properties.IsHorizontalMouseWheel)
                return;

            double notches = properties.MouseWheelDelta / WheelDeltaPerNotch;
            foreach (WheelGestureRecognizer recognizer in recognizers)
                recognizer.SendTurned(notches);

            // The turn is the view's: what the view is in does not scroll with it.
            eventArgs.Handled = true;
        }

        private void OnRootPointerMoved(object sender, PointerRoutedEventArgs eventArgs)
        {
            if (_pointer is null || eventArgs.Pointer.PointerId != _pointer.PointerId || _isHeld)
                return;

            Windows.Foundation.Point position = eventArgs.GetCurrentPoint(null).Position;
            if (Math.Abs(position.X - _startPosition.X) >= MoveTolerance || Math.Abs(position.Y - _startPosition.Y) >= MoveTolerance)
                EndPress();
        }

        private void OnRootPointerReleased(object sender, PointerRoutedEventArgs eventArgs)
        {
            if (_pointer is not null && eventArgs.Pointer.PointerId == _pointer.PointerId)
                EndPress();
        }

        // Elements inside the window take and give back the pointer during a press (a list's item does); only the window
        // losing the pointer it took after the hold ends the press.
        private void OnRootPointerCaptureLost(object sender, PointerRoutedEventArgs eventArgs)
        {
            if (_pointer is not null && eventArgs.Pointer.PointerId == _pointer.PointerId && ReferenceEquals(eventArgs.OriginalSource, _root))
                EndPress();
        }

        private void OnTimerTick(DispatcherQueueTimer timer, object eventArgs)
        {
            _timer.Stop();
            if (_pointer is null || _root is null)
                return;

            _isHeld = true;
            _skipsNextTap = true;
            _root.CapturePointer(_pointer);
            foreach (LongPressGestureRecognizer recognizer in FindRecognizers<LongPressGestureRecognizer>())
                recognizer.SendPressed();
        }

        private void EndPress()
        {
            _timer.Stop();
            if (_root is not null)
            {
                _root.RemoveHandler(UIElement.PointerMovedEvent, _rootMovedHandler);
                _root.RemoveHandler(UIElement.PointerReleasedEvent, _rootReleasedHandler);
                _root.RemoveHandler(UIElement.PointerCanceledEvent, _rootReleasedHandler);
                _root.RemoveHandler(UIElement.PointerCaptureLostEvent, _rootCaptureLostHandler);
                if (_isHeld && _pointer is not null)
                    _root.ReleasePointerCapture(_pointer);
            }

            _pointer = null;
            _root = null;
            _isHeld = false;
        }

        // Read when the gesture happens: the view's recognizers can change after it was enabled.
        private List<TRecognizer> FindRecognizers<TRecognizer>() where TRecognizer : IGestureRecognizer
        {
            IEnumerable<TRecognizer> query =
                from recognizer in _view.GestureRecognizers
                where recognizer is TRecognizer
                select (TRecognizer)recognizer;

            return query.ToList();
        }

        private static bool IsKeyDown(VirtualKey key) =>
            InputKeyboardSource.GetKeyStateForCurrentThread(key).HasFlag(CoreVirtualKeyStates.Down);
    }
}
