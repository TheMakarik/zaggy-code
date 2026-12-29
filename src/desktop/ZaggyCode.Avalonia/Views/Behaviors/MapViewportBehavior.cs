using System.Diagnostics.CodeAnalysis;
using ZaggyCode.Avalonia.Views.Records;

namespace ZaggyCode.Avalonia.Views.Behaviors;

public sealed class MapViewportBehavior : Behavior<MapControl>
{
    public static readonly StyledProperty<double> MinZoomProperty =
        AvaloniaProperty.Register<MapViewportBehavior, double>(nameof(MinZoom), 0.4);

    public static readonly StyledProperty<double> MaxZoomProperty =
        AvaloniaProperty.Register<MapViewportBehavior, double>(nameof(MaxZoom), 4.0);

    public static readonly StyledProperty<double> ZoomFactorProperty =
        AvaloniaProperty.Register<MapViewportBehavior, double>(nameof(ZoomFactor), 1.15);

    private bool _isDragging;
    private Point _lastPointerPosition;
    private Cursor? _previousCursor;
    private Cursor? _dragCursor;

    public double MinZoom
    {
        get => GetValue(MinZoomProperty);
        set => SetValue(MinZoomProperty, value);
    }

    public double MaxZoom
    {
        get => GetValue(MaxZoomProperty);
        set => SetValue(MaxZoomProperty, value);
    }

    public double ZoomFactor
    {
        get => GetValue(ZoomFactorProperty);
        set => SetValue(ZoomFactorProperty, value);
    }

    protected override void OnAttached()
    {
        base.OnAttached();
        if (AssociatedObject is null)
            return;

        AssociatedObject.AddHandler(InputElement.PointerWheelChangedEvent, OnPointerWheelChanged, RoutingStrategies.Tunnel);
        AssociatedObject.AddHandler(InputElement.PointerPressedEvent, OnPointerPressed, RoutingStrategies.Tunnel);
        AssociatedObject.AddHandler(InputElement.PointerMovedEvent, OnPointerMoved, RoutingStrategies.Tunnel);
        AssociatedObject.AddHandler(InputElement.PointerReleasedEvent, OnPointerReleased, RoutingStrategies.Tunnel);
        AssociatedObject.AddHandler(InputElement.PointerCaptureLostEvent, OnPointerCaptureLost, RoutingStrategies.Bubble);
    }

    protected override void OnDetaching()
    {
        base.OnDetaching();
        if (AssociatedObject is null)
            return;

        EndDrag(null);
        AssociatedObject.RemoveHandler(InputElement.PointerWheelChangedEvent, OnPointerWheelChanged);
        AssociatedObject.RemoveHandler(InputElement.PointerPressedEvent, OnPointerPressed);
        AssociatedObject.RemoveHandler(InputElement.PointerMovedEvent, OnPointerMoved);
        AssociatedObject.RemoveHandler(InputElement.PointerReleasedEvent, OnPointerReleased);
        AssociatedObject.RemoveHandler(InputElement.PointerCaptureLostEvent, OnPointerCaptureLost);
    }

    private void OnPointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        MapControl? map = AssociatedObject;
        if (!CanHandleWheel(map, e.Delta.Y))
            return;

        double oldZoom = NormalizeZoom(map!.Zoom);
        double factor = Math.Pow(ZoomFactor, e.Delta.Y);
        if (!IsUsableZoomValue(factor))
            return;

        double newZoom = Math.Clamp(oldZoom * factor, MinZoom, MaxZoom);
        if (newZoom != oldZoom)
        {
            Point cursor = e.GetPosition(map);
            map.PanOffset = CalculateZoomedPanOffset(map.Bounds.Size, map.PanOffset, cursor, oldZoom, newZoom);
            map.Zoom = newZoom;
        }

        e.Handled = true;
    }

    private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        MapControl? map = AssociatedObject;
        if (map is null)
            return;

        PointerPointProperties properties = e.GetCurrentPoint(map).Properties;
        if (!IsPanButtonPressed(properties))
            return;

        _isDragging = true;
        _lastPointerPosition = e.GetPosition(map);
        _previousCursor = map.Cursor;
        _dragCursor ??= new Cursor(StandardCursorType.SizeAll);
        map.Cursor = _dragCursor;

        e.Pointer.Capture(map);
        e.Handled = true;
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        MapControl? map = AssociatedObject;
        if (!CanContinueDrag(map, _isDragging))
            return;

        Point current = e.GetPosition(map);
        double deltaX = current.X - _lastPointerPosition.X;
        double deltaY = current.Y - _lastPointerPosition.Y;
        _lastPointerPosition = current;

        map!.PanOffset = new PixelOffset(map.PanOffset.X + deltaX, map.PanOffset.Y + deltaY);
        e.Handled = true;
    }

    private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (!_isDragging)
            return;

        EndDrag(e.Pointer);
        e.Handled = true;
    }

    private void OnPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        EndDrag(null);
    }

    private void EndDrag(IPointer? pointer)
    {
        if (!_isDragging)
            return;

        _isDragging = false;
        pointer?.Capture(null);

        if (AssociatedObject is not null)
            AssociatedObject.Cursor = _previousCursor;
    }

    private static PixelOffset CalculateZoomedPanOffset(
        Size viewportSize,
        PixelOffset oldPanOffset,
        Point cursor,
        double oldZoom,
        double newZoom)
    {
        double centerX = viewportSize.Width / 2.0;
        double centerY = viewportSize.Height / 2.0;
        double ratio = newZoom / oldZoom;

        double cursorFromCenterX = cursor.X - centerX;
        double cursorFromCenterY = cursor.Y - centerY;

        double newPanX = cursorFromCenterX - (cursorFromCenterX - oldPanOffset.X) * ratio;
        double newPanY = cursorFromCenterY - (cursorFromCenterY - oldPanOffset.Y) * ratio;

        return new PixelOffset(newPanX, newPanY);
    }

    private static double NormalizeZoom(double zoom)
        => IsUsableZoomValue(zoom) ? zoom : 1.0;

    private static bool CanHandleWheel([NotNullWhen(true)] MapControl? map, double deltaY)
    {
        if (map is null)
            return false;

        return deltaY != 0;
    }
    
    private static bool CanContinueDrag([NotNullWhen(true)] MapControl? map, bool isDragging)
    {
        if (map is null)
            return false;

        return isDragging;
    }

    private static bool IsPanButtonPressed(PointerPointProperties properties)
        => properties.IsLeftButtonPressed || properties.IsMiddleButtonPressed;

    private static bool IsUsableZoomValue(double value)
        => double.IsFinite(value) && value > 0;
}
