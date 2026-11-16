using System.ComponentModel;
using AzurLaneModManager.Mvvm;
using AzurLaneModManager.Ui.Animations;

namespace AzurLaneModManager.Ui.Views;

/// <summary>
/// A settings row whose value is typed in place, showing the <see cref="InlineValueEntry"/> it is given: a click or tap slides its field open, and taking or
///  cancelling the value slides it closed.
/// The row's title, description and the field's words around it come from the page, as do the looks of the title and the description.
/// </summary>
public partial class InlineValueEntryView : ContentView
{
    public static readonly BindableProperty EntryProperty = BindableProperty.Create(
        nameof(Entry),
        typeof(InlineValueEntry),
        typeof(InlineValueEntryView),
        propertyChanged: OnEntryChanged);

    public static readonly BindableProperty TitleProperty = BindableProperty.Create(nameof(Title), typeof(string), typeof(InlineValueEntryView), string.Empty);

    public static readonly BindableProperty DetailProperty = BindableProperty.Create(nameof(Detail), typeof(string), typeof(InlineValueEntryView), string.Empty);

    public static readonly BindableProperty TitleStyleProperty = BindableProperty.Create(nameof(TitleStyle), typeof(Style), typeof(InlineValueEntryView));

    public static readonly BindableProperty DetailStyleProperty = BindableProperty.Create(nameof(DetailStyle), typeof(Style), typeof(InlineValueEntryView));

    public static readonly BindableProperty AcceptTextProperty = BindableProperty.Create(nameof(AcceptText), typeof(string), typeof(InlineValueEntryView), string.Empty);

    public static readonly BindableProperty PlaceholderProperty = BindableProperty.Create(nameof(Placeholder), typeof(string), typeof(InlineValueEntryView), string.Empty);

    public static readonly BindableProperty KeyboardProperty = BindableProperty.Create(nameof(Keyboard), typeof(Keyboard), typeof(InlineValueEntryView), Keyboard.Default);

    public static readonly BindableProperty PrefixProperty = BindableProperty.Create(nameof(Prefix), typeof(string), typeof(InlineValueEntryView), string.Empty);

    public static readonly BindableProperty SuffixProperty = BindableProperty.Create(nameof(Suffix), typeof(string), typeof(InlineValueEntryView), string.Empty);

    public static readonly BindableProperty FieldWidthProperty = BindableProperty.Create(
        nameof(FieldWidth),
        typeof(GridLength),
        typeof(InlineValueEntryView),
        GridLength.Star,
        propertyChanged: OnFieldWidthChanged);

    private static readonly TimeSpan SlideLength = TimeSpan.FromMilliseconds(180);

    public InlineValueEntry? Entry
    {
        get => (InlineValueEntry?)GetValue(EntryProperty);
        set => SetValue(EntryProperty, value);
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>
    /// The line under the title, and under the field while it is open: the value, or what happens with it ("Connecting to…").
    /// </summary>
    public string Detail
    {
        get => (string)GetValue(DetailProperty);
        set => SetValue(DetailProperty, value);
    }

    public Style? TitleStyle
    {
        get => (Style?)GetValue(TitleStyleProperty);
        set => SetValue(TitleStyleProperty, value);
    }

    public Style? DetailStyle
    {
        get => (Style?)GetValue(DetailStyleProperty);
        set => SetValue(DetailStyleProperty, value);
    }

    /// <summary>
    /// The text of the button that takes the value: "Connect", "Save".
    /// </summary>
    public string AcceptText
    {
        get => (string)GetValue(AcceptTextProperty);
        set => SetValue(AcceptTextProperty, value);
    }

    /// <summary>
    /// What the empty field shows.
    /// </summary>
    public string Placeholder
    {
        get => (string)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    public Keyboard Keyboard
    {
        get => (Keyboard)GetValue(KeyboardProperty);
        set => SetValue(KeyboardProperty, value);
    }

    /// <summary>
    /// The words before the field ("Below"); none when empty.
    /// </summary>
    public string Prefix
    {
        get => (string)GetValue(PrefixProperty);
        set => SetValue(PrefixProperty, value);
    }

    /// <summary>
    /// The words after the field ("GB free"); none when empty.
    /// </summary>
    public string Suffix
    {
        get => (string)GetValue(SuffixProperty);
        set => SetValue(SuffixProperty, value);
    }

    /// <summary>
    /// The field's width: the room the words and the buttons leave by default, or a fixed width for a short value.
    /// </summary>
    public GridLength FieldWidth
    {
        get => (GridLength)GetValue(FieldWidthProperty);
        set => SetValue(FieldWidthProperty, value);
    }

    public InlineValueEntryView()
    {
        InitializeComponent();
    }

    private static void OnEntryChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((InlineValueEntryView)bindable).Follow((InlineValueEntry?)oldValue, (InlineValueEntry?)newValue);

    private static void OnFieldWidthChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((InlineValueEntryView)bindable).FieldColumn.Width = (GridLength)newValue;

    // A new entry shows its state at once; only its changes after that slide.
    private void Follow(InlineValueEntry? oldEntry, InlineValueEntry? newEntry)
    {
        if (oldEntry is not null)
            oldEntry.PropertyChanged -= OnEntryPropertyChanged;

        if (newEntry is null)
            return;

        newEntry.PropertyChanged += OnEntryPropertyChanged;
        Chevron.Opacity = newEntry.IsOpen ? 0 : 1;
        if (newEntry.IsOpen)
            CreateOpening().Complete();
        else
            CreateClosing().Complete();
    }

    private void OnEntryPropertyChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName != nameof(InlineValueEntry.IsOpen) || sender is not InlineValueEntry entry)
            return;

        if (entry.IsOpen)
            Open();
        else
            Close();
    }

    private void Open()
    {
        CreateOpening().Run();
        new Tween(Chevron).OpacityTo(0).Over(SlideLength).Run();
        ValueField.Focus();
    }

    private void Close()
    {
        CreateClosing().Run();
        new Tween(Chevron).OpacityTo(1).Over(SlideLength).Run();
    }

    // The field opens to the height its row needs at the row's width; once open it follows its row again, for example when the window is resized.
    // Before the view's first layout there is no width yet, and the row is measured without one.
    private Tween CreateOpening()
    {
        FieldArea.IsVisible = true;
        double width = FieldArea.Width > 0 ? FieldArea.Width : double.PositiveInfinity;
        double height = FieldRow.Measure(width, double.PositiveInfinity).Height;

        return new Tween(FieldArea)
            .HeightTo(height)
            .OpacityTo(1)
            .Over(SlideLength)
            .Ease(Easing.CubicOut)
            .AfterFinish(view => view.HeightRequest = -1);
    }

    private Tween CreateClosing() =>
        new Tween(FieldArea)
            .HeightTo(0)
            .OpacityTo(0)
            .Over(SlideLength)
            .Ease(Easing.CubicIn)
            .AfterFinish(view => view.IsVisible = false);
}
