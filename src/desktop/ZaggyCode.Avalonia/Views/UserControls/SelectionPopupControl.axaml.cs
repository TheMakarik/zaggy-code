namespace ZaggyCode.Avalonia.Views.UserControls;

public sealed partial class SelectionPopupControl : UserControl
{
    public static readonly StyledProperty<Button?> TargetProperty =
        AvaloniaProperty.Register<SelectionPopupControl, Button?>(nameof(Target));

    public static readonly StyledProperty<bool> IsOpenProperty =
        AvaloniaProperty.Register<SelectionPopupControl, bool>(nameof(IsOpen));

    public static readonly StyledProperty<IEnumerable?> ItemsSourceProperty =
        AvaloniaProperty.Register<SelectionPopupControl, IEnumerable?>(nameof(ItemsSource));

    public static readonly StyledProperty<object?> SelectedItemProperty =
        AvaloniaProperty.Register<SelectionPopupControl, object?>(nameof(SelectedItem));

    public static readonly StyledProperty<ICommand?> SelectionCommandProperty =
        AvaloniaProperty.Register<SelectionPopupControl, ICommand?>(nameof(SelectionCommand));

    public static readonly StyledProperty<PlacementMode> PlacementProperty =
        AvaloniaProperty.Register<SelectionPopupControl, PlacementMode>(nameof(Placement), PlacementMode.Top);

    public static readonly StyledProperty<double> HorizontalOffsetProperty =
        AvaloniaProperty.Register<SelectionPopupControl, double>(nameof(HorizontalOffset));

    public static readonly StyledProperty<double> VerticalOffsetProperty =
        AvaloniaProperty.Register<SelectionPopupControl, double>(nameof(VerticalOffset));

    public static readonly StyledProperty<double> MaxContentWidthProperty =
        AvaloniaProperty.Register<SelectionPopupControl, double>(nameof(MaxContentWidth), 340);

    private readonly ReactiveCommand<SelectionPopupItem, RxVoid> _selectItemCommand;
    private INotifyCollectionChanged? _itemsCollection;

    public ObservableCollection<SelectionPopupItem> Entries { get; } = [];

    public Button? Target
    {
        get => GetValue(TargetProperty);
        set => SetValue(TargetProperty, value);
    }

    public bool IsOpen
    {
        get => GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    public IEnumerable? ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public object? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    public ICommand? SelectionCommand
    {
        get => GetValue(SelectionCommandProperty);
        set => SetValue(SelectionCommandProperty, value);
    }

    public PlacementMode Placement
    {
        get => GetValue(PlacementProperty);
        set => SetValue(PlacementProperty, value);
    }

    public double HorizontalOffset
    {
        get => GetValue(HorizontalOffsetProperty);
        set => SetValue(HorizontalOffsetProperty, value);
    }

    public double VerticalOffset
    {
        get => GetValue(VerticalOffsetProperty);
        set => SetValue(VerticalOffsetProperty, value);
    }

    public double MaxContentWidth
    {
        get => GetValue(MaxContentWidthProperty);
        set => SetValue(MaxContentWidthProperty, value);
    }

    public SelectionPopupControl()
    {
        _selectItemCommand = ReactiveCommand.Create<SelectionPopupItem>(SelectItem);
        InitializeComponent();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == TargetProperty)
            UpdateTarget((Button?)change.OldValue, (Button?)change.NewValue);
        else if (change.Property == ItemsSourceProperty)
            UpdateItemsSource((IEnumerable?)change.NewValue);
        else if (change.Property == SelectedItemProperty)
            UpdateSelection();
    }

    private void UpdateTarget(Button? oldTarget, Button? newTarget)
    {
        if (oldTarget is not null)
            oldTarget.Click -= OnTargetClick;

        if (newTarget is not null)
            newTarget.Click += OnTargetClick;
    }

    private void UpdateItemsSource(IEnumerable? itemsSource)
    {
        if (_itemsCollection is not null)
            _itemsCollection.CollectionChanged -= OnItemsSourceCollectionChanged;

        _itemsCollection = itemsSource as INotifyCollectionChanged;

        if (_itemsCollection is not null)
            _itemsCollection.CollectionChanged += OnItemsSourceCollectionChanged;

        RebuildEntries();
    }

    private void OnItemsSourceCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        => RebuildEntries();

    private void RebuildEntries()
    {
        Entries.Clear();

        if (ItemsSource is null)
            return;

        foreach (var value in ItemsSource)
        {
            Entries.Add(new SelectionPopupItem(value)
            {
                SelectCommand = _selectItemCommand,
                IsSelected = IsSelectedValue(value)
            });
        }
    }

    private void UpdateSelection()
    {
        foreach (var entry in Entries)
            entry.IsSelected = IsSelectedValue(entry.Value);
    }

    private bool IsSelectedValue(object? value)
        => string.Equals(value?.ToString(), SelectedItem?.ToString(), StringComparison.Ordinal);

    private void OnTargetClick(object? sender, RoutedEventArgs e)
        => IsOpen = !IsOpen;

    private void SelectItem(SelectionPopupItem item)
    {
        if (SelectionCommand is { } command && command.CanExecute(item.Value))
            command.Execute(item.Value);

        IsOpen = false;
    }
}
