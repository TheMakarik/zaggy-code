using Avalonia.Xaml.Interactivity;

namespace ZaggyCode.Avalonia.Views.Behaviors;

public sealed class MapPanelMarginBehavior : Behavior<Control>
{
    private static readonly Thickness LeftPositionMargin = new(10, 12, 6, 12);
    private static readonly Thickness RightPositionMargin = new(6, 12, 12, 12);

    public static readonly StyledProperty<bool> IsSwappedProperty =
        AvaloniaProperty.Register<MapPanelMarginBehavior, bool>(nameof(IsSwapped));

    public bool IsSwapped
    {
        get => GetValue(IsSwappedProperty);
        set => SetValue(IsSwappedProperty, value);
    }

    protected override void OnAttached()
    {
        base.OnAttached();
        ApplyMargin();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == IsSwappedProperty)
            ApplyMargin();
    }

    private void ApplyMargin()
    {
        if (AssociatedObject is null)
            return;

        AssociatedObject.Margin = IsSwapped ? LeftPositionMargin : RightPositionMargin;
    }
}
