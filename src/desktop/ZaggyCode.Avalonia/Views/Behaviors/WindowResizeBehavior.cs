using Avalonia.Xaml.Interactivity;

namespace ZaggyCode.Avalonia.Views.Behaviors;

public sealed class WindowResizeBehavior : Behavior<Border>
{
    public static readonly StyledProperty<string> EdgeProperty =
        AvaloniaProperty.Register<WindowResizeBehavior, string>(nameof(Edge), nameof(WindowEdge.North));

    public string Edge
    {
        get => GetValue(EdgeProperty);
        set => SetValue(EdgeProperty, value);
    }

    protected override void OnAttached()
    {
        base.OnAttached();

        if (AssociatedObject is not null)
            AssociatedObject.PointerPressed += OnPointerPressed;
    }

    protected override void OnDetaching()
    {
        if (AssociatedObject is not null)
            AssociatedObject.PointerPressed -= OnPointerPressed;

        base.OnDetaching();
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (AssociatedObject is null)
            return;

        if (TopLevel.GetTopLevel(AssociatedObject) is not Window window)
            return;

        if (!Enum.TryParse<WindowEdge>(Edge, out var edge))
            return;

        window.BeginResizeDrag(edge, e);
    }
}
