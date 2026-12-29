using ZaggyCode.Avalonia.Views.Records;

namespace ZaggyCode.Avalonia.Views.UserControls;

// Игровое поле только рисует данные карты и анимации. Логическое состояние робота
// живёт в исполнителе, сюда оно приходит через IRobotGameMapProxy.
public sealed partial class MapControl : UserControl
{
    private const double MinCellSize = 6;
    private const double MaxCellSize = 80;
    private const double FallbackCellSize = 40;
    private const double DefaultMoveStepSeconds = 0.22;
    private const double DefaultSadSeconds = 0.4;
    private const double BumpFactor = 0.3;
    private const double FlashPeakOpacity = 0.8;
    private const double DefaultDrawnOpacity = 0.5;
    private const double RobotScale = 0.7;
    private const double CellBorderThickness = 1;
    private const double CoinSizeFactor = 0.6;
    private const double WallThicknessFactor = 0.15;
    private const double DefaultRequireDrawMarkFraction = 0.25;
    private const double DefaultRequireDrawMarkThickness = 2.0;
    private const double RequireDrawMarkCanvasSize = 16.0;
    private const double RequireDrawMarkInset = 1.0;
    private const int GoalCellsPerSide = 8;
    private const int BumpDurationMilliseconds = 200;
    private const int FlashDurationMilliseconds = 200;

    private readonly Dictionary<Cell, GamePoint> _points = [];
    private readonly HashSet<Cell> _drawnPoints = [];
    private readonly HashSet<Cell> _hiddenCoins = [];
    private readonly ConcurrentQueue<PendingMove> _pendingMoves = [];

    private RobotMap? _map;
    private RobotDirection _robotDirection = RobotDirection.Down;

    private IImage? _coin;
    private IImage? _front;
    private IImage? _back;
    private IImage? _left;
    private IImage? _right;
    private IImage? _frontLaggy;
    private IImage? _backLaggy;
    private IImage? _leftLaggy;
    private IImage? _rightLaggy;
    private IImage? _sad;

    private CancellationTokenSource? _pumpCancellation;
    private CancellationTokenSource? _flashCancellation;
    private CancellationTokenSource? _collisionCancellation;
    private int _pumpGeneration;
    private bool _isPumpRunning;
    private bool _isDead;
    private bool _isLaggy;

    private RenderPosition _renderPosition;
    private Cell _flashCell;
    private Cell _animationTarget;

    public RobotMap? Map
    {
        get => GetValue(MapProperty);
        set => SetValue(MapProperty, value);
    }

    public string? CoinPath
    {
        get => GetValue(CoinPathProperty);
        set => SetValue(CoinPathProperty, value);
    }

    public string? FrontPath
    {
        get => GetValue(FrontPathProperty);
        set => SetValue(FrontPathProperty, value);
    }

    public string? BackPath
    {
        get => GetValue(BackPathProperty);
        set => SetValue(BackPathProperty, value);
    }

    public string? LeftPath
    {
        get => GetValue(LeftPathProperty);
        set => SetValue(LeftPathProperty, value);
    }

    public string? RightPath
    {
        get => GetValue(RightPathProperty);
        set => SetValue(RightPathProperty, value);
    }

    public string? FrontLaggyPath
    {
        get => GetValue(FrontLaggyPathProperty);
        set => SetValue(FrontLaggyPathProperty, value);
    }

    public string? BackLaggyPath
    {
        get => GetValue(BackLaggyPathProperty);
        set => SetValue(BackLaggyPathProperty, value);
    }

    public string? LeftLaggyPath
    {
        get => GetValue(LeftLaggyPathProperty);
        set => SetValue(LeftLaggyPathProperty, value);
    }

    public string? RightLaggyPath
    {
        get => GetValue(RightLaggyPathProperty);
        set => SetValue(RightLaggyPathProperty, value);
    }

    public string? SadPath
    {
        get => GetValue(SadPathProperty);
        set => SetValue(SadPathProperty, value);
    }

    public double MoveStepSeconds
    {
        get => GetValue(MoveStepSecondsProperty);
        set => SetValue(MoveStepSecondsProperty, value);
    }

    public double SadSeconds
    {
        get => GetValue(SadSecondsProperty);
        set => SetValue(SadSecondsProperty, value);
    }

    public double FixedCellSize
    {
        get => GetValue(FixedCellSizeProperty);
        set => SetValue(FixedCellSizeProperty, value);
    }

    public double Zoom
    {
        get => GetValue(ZoomProperty);
        set => SetValue(ZoomProperty, value);
    }

    public PixelOffset PanOffset
    {
        get => GetValue(PanOffsetProperty);
        set => SetValue(PanOffsetProperty, value);
    }

    public Thickness MarginUnits
    {
        get => GetValue(MarginUnitsProperty);
        set => SetValue(MarginUnitsProperty, value);
    }

    public IBrush? SeaBrush
    {
        get => GetValue(SeaBrushProperty);
        set => SetValue(SeaBrushProperty, value);
    }

    public IBrush? PaintedBrush
    {
        get => GetValue(PaintedBrushProperty);
        set => SetValue(PaintedBrushProperty, value);
    }

    public static readonly StyledProperty<RobotMap?> MapProperty =
        AvaloniaProperty.Register<MapControl, RobotMap?>(nameof(Map));

    public static readonly StyledProperty<string?> CoinPathProperty =
        AvaloniaProperty.Register<MapControl, string?>(nameof(CoinPath));

    public static readonly StyledProperty<string?> FrontPathProperty =
        AvaloniaProperty.Register<MapControl, string?>(nameof(FrontPath));

    public static readonly StyledProperty<string?> BackPathProperty =
        AvaloniaProperty.Register<MapControl, string?>(nameof(BackPath));

    public static readonly StyledProperty<string?> LeftPathProperty =
        AvaloniaProperty.Register<MapControl, string?>(nameof(LeftPath));

    public static readonly StyledProperty<string?> RightPathProperty =
        AvaloniaProperty.Register<MapControl, string?>(nameof(RightPath));

    public static readonly StyledProperty<string?> FrontLaggyPathProperty =
        AvaloniaProperty.Register<MapControl, string?>(nameof(FrontLaggyPath));

    public static readonly StyledProperty<string?> BackLaggyPathProperty =
        AvaloniaProperty.Register<MapControl, string?>(nameof(BackLaggyPath));

    public static readonly StyledProperty<string?> LeftLaggyPathProperty =
        AvaloniaProperty.Register<MapControl, string?>(nameof(LeftLaggyPath));

    public static readonly StyledProperty<string?> RightLaggyPathProperty =
        AvaloniaProperty.Register<MapControl, string?>(nameof(RightLaggyPath));

    public static readonly StyledProperty<string?> SadPathProperty =
        AvaloniaProperty.Register<MapControl, string?>(nameof(SadPath));

    public static readonly StyledProperty<double> MoveStepSecondsProperty =
        AvaloniaProperty.Register<MapControl, double>(nameof(MoveStepSeconds), DefaultMoveStepSeconds);

    public static readonly StyledProperty<double> SadSecondsProperty =
        AvaloniaProperty.Register<MapControl, double>(nameof(SadSeconds), DefaultSadSeconds);

    public static readonly StyledProperty<double> FixedCellSizeProperty =
        AvaloniaProperty.Register<MapControl, double>(nameof(FixedCellSize), 0.0);

    public static readonly StyledProperty<double> ZoomProperty =
        AvaloniaProperty.Register<MapControl, double>(nameof(Zoom), 1.0);

    public static readonly StyledProperty<PixelOffset> PanOffsetProperty =
        AvaloniaProperty.Register<MapControl, PixelOffset>(nameof(PanOffset), new PixelOffset(0, 0));

    public static readonly StyledProperty<Thickness> MarginUnitsProperty =
        AvaloniaProperty.Register<MapControl, Thickness>(nameof(MarginUnits), new Thickness(0));

    public static readonly StyledProperty<IBrush?> SeaBrushProperty =
        AvaloniaProperty.Register<MapControl, IBrush?>(nameof(SeaBrush));

    public static readonly StyledProperty<IBrush?> PaintedBrushProperty =
        AvaloniaProperty.Register<MapControl, IBrush?>(nameof(PaintedBrush));

    public MapControl()
    {
        InitializeComponent();
        Focusable = true;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == MapProperty)
        {
            SetMap(change.NewValue as RobotMap);
            ResetView();
            Reset();
            InvalidateMeasure();
            InvalidateVisual();
        }
        else if (change.Property == CoinPathProperty)
        {
            ReloadCoin();
        }
        else if (IsSpritePathProperty(change.Property))
        {
            ReloadSprites();
        }
        else if (IsLayoutProperty(change.Property))
        {
            InvalidateMeasure();
            InvalidateVisual();
        }
        else if (IsViewportProperty(change.Property))
        {
            ArrangeRobot(Bounds.Size);
            InvalidateVisual();
        }
        else if (IsBrushProperty(change.Property))
        {
            InvalidateVisual();
        }
    }

    private static bool IsSpritePathProperty(AvaloniaProperty property)
        => property == FrontPathProperty
           || property == BackPathProperty
           || property == LeftPathProperty
           || property == RightPathProperty
           || property == FrontLaggyPathProperty
           || property == BackLaggyPathProperty
           || property == LeftLaggyPathProperty
           || property == RightLaggyPathProperty
           || property == SadPathProperty;

    private static bool IsLayoutProperty(AvaloniaProperty property)
        => property == FixedCellSizeProperty
           || property == MarginUnitsProperty;

    private static bool IsViewportProperty(AvaloniaProperty property)
        => property == ZoomProperty
           || property == PanOffsetProperty;

    private static bool IsBrushProperty(AvaloniaProperty property)
        => property == SeaBrushProperty
           || property == PaintedBrushProperty;

    private void SetMap(RobotMap? map)
    {
        _map = map;
        _points.Clear();

        if (map is null)
            return;

        foreach (GamePoint point in map.Points)
            _points[new Cell(point.X, point.Y)] = point;
    }

    private void ReloadCoin()
    {
        _coin = LoadImage(CoinPath);
        InvalidateVisual();
    }

    private void ReloadSprites()
    {
        _front = LoadImage(FrontPath);
        _back = LoadImage(BackPath);
        _left = LoadImage(LeftPath);
        _right = LoadImage(RightPath);
        _frontLaggy = LoadImage(FrontLaggyPath);
        _backLaggy = LoadImage(BackLaggyPath);
        _leftLaggy = LoadImage(LeftLaggyPath);
        _rightLaggy = LoadImage(RightLaggyPath);
        _sad = LoadImage(SadPath);

        UpdateRobotSprite();
    }

    private static IImage? LoadImage(string? path)
    {
        if (!CanLoadImage(path))
            return null;

        return Path.GetExtension(path!).Equals(".svg", StringComparison.OrdinalIgnoreCase)
            ? new SvgImage { Source = SvgSource.Load(path!) }
            : new Bitmap(path!);
    }

    private static bool CanLoadImage(string? path)
        => !string.IsNullOrWhiteSpace(path) && File.Exists(path);

    public void Reset()
    {
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(Reset);
            return;
        }

        StopMoves();
        CancelCollisionAnimation();
        CancelFlashAnimation();

        _isDead = false;
        _isLaggy = false;
        _drawnPoints.Clear();
        _hiddenCoins.Clear();
        _robotDirection = RobotDirection.Down;

        GamePoint? spawn = _points.Values.FirstOrDefault(point => point.IsSpawn);
        int column = spawn?.X ?? 0;
        int row = spawn?.Y ?? 0;

        _renderPosition = new RenderPosition(column, row);
        _animationTarget = new Cell(column, row);
        RobotImage.IsVisible = true;

        UpdateRobotSprite();
        ArrangeRobot(Bounds.Size);
        InvalidateVisual();
    }

    public void SetRobotPosition(int column, int row, RobotDirection direction)
    {
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(() => SetRobotPosition(column, row, direction));
            return;
        }

        if (_isDead)
            return;

        EnqueueMove(new Cell(column, row), direction);
    }

    public void SetCellDrawn(int column, int row, bool drawn)
    {
        Cell cell = new Cell(column, row);
        RunOnUiThread(() =>
        {
            if (drawn)
                _drawnPoints.Add(cell);
            else
                _drawnPoints.Remove(cell);
        });
    }

    public void SetCellCollected(int column, int row, bool collected)
    {
        Cell cell = new Cell(column, row);
        RunOnUiThread(() =>
        {
            if (collected)
                _hiddenCoins.Add(cell);
            else
                _hiddenCoins.Remove(cell);
        });
    }

    public void FlashCell(int column, int row)
    {
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(() => FlashCell(column, row));
            return;
        }

        MapLayout layout = CalculateLayout(Bounds.Size);
        if (layout.CellSize <= 0)
            return;

        CancelFlashAnimation();
        _flashCancellation = new CancellationTokenSource();

        _flashCell = new Cell(column, row);

        PixelOffset offset = layout.Offset;
        double cell = layout.CellSize;
        double x = offset.X + column * cell;
        double y = offset.Y + row * cell;

        FlashOverlay.Width = cell;
        FlashOverlay.Height = cell;
        FlashOverlay.Opacity = FlashPeakOpacity;
        FlashOverlay.IsVisible = true;
        Canvas.SetLeft(FlashOverlay, x);
        Canvas.SetTop(FlashOverlay, y);

        Animation animation = new Animation
        {
            Duration = TimeSpan.FromMilliseconds(FlashDurationMilliseconds),
            FillMode = FillMode.Forward,
            Children =
            {
                new KeyFrame { Cue = new Cue(0.0), Setters = { new Setter(OpacityProperty, FlashPeakOpacity) } },
                new KeyFrame { Cue = new Cue(1.0), Setters = { new Setter(OpacityProperty, 0.0) } }
            }
        };

        _ = RunFlashAnimationAsync(animation, _flashCancellation.Token);
    }

    public void PlayCollisionAnimation(RobotDirection? attemptedDirection, int column, int row)
    {
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(() => PlayCollisionAnimation(attemptedDirection, column, row));
            return;
        }

        if (_isDead)
            return;

        _isDead = true;
        StopMoves();
        CancelCollisionAnimation();
        _collisionCancellation = new CancellationTokenSource();

        _renderPosition = new RenderPosition(column, row);
        _animationTarget = new Cell(column, row);
        ArrangeRobot(Bounds.Size);

        RobotImage.Source = _sad;
        RobotImage.IsVisible = true;

        _ = RunCollisionAnimationAsync(attemptedDirection, column, row, _collisionCancellation.Token);
    }

    private async Task RunCollisionAnimationAsync(
        RobotDirection? attemptedDirection,
        int column,
        int row,
        CancellationToken cancellationToken)
    {
        MapLayout layout = CalculateLayout(Bounds.Size);
        double cell = layout.CellSize;

        if (CanRunBumpAnimation(cell, attemptedDirection))
        {
            CellOffset bump = ResolveBumpOffset(attemptedDirection!.Value);
            TranslateTransform transform = new TranslateTransform();
            RobotImage.RenderTransform = transform;

            Animation bumpAnimation = new Animation
            {
                Duration = TimeSpan.FromMilliseconds(BumpDurationMilliseconds),
                FillMode = FillMode.Forward,
                Children =
                {
                    new KeyFrame
                    {
                        Cue = new Cue(0.0),
                        Setters =
                        {
                            new Setter(TranslateTransform.XProperty, 0.0),
                            new Setter(TranslateTransform.YProperty, 0.0)
                        }
                    },
                    new KeyFrame
                    {
                        Cue = new Cue(0.5),
                        Setters =
                        {
                            new Setter(TranslateTransform.XProperty, bump.ColumnDelta * cell * BumpFactor),
                            new Setter(TranslateTransform.YProperty, bump.RowDelta * cell * BumpFactor)
                        }
                    },
                    new KeyFrame
                    {
                        Cue = new Cue(1.0),
                        Setters =
                        {
                            new Setter(TranslateTransform.XProperty, 0.0),
                            new Setter(TranslateTransform.YProperty, 0.0)
                        }
                    }
                }
            };

            try
            {
                await bumpAnimation.RunAsync(RobotImage, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            RobotImage.RenderTransform = null;
        }

        try
        {
            await Task.Delay(TimeSpan.FromSeconds(Math.Max(0, SadSeconds)), cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        if (cancellationToken.IsCancellationRequested)
            return;

        _isDead = false;
        _isLaggy = true;
        _renderPosition = new RenderPosition(column, row);
        _animationTarget = new Cell(column, row);
        ArrangeRobot(Bounds.Size);
        UpdateRobotSprite();
    }

    private static bool CanRunBumpAnimation(double cell, RobotDirection? attemptedDirection)
        => cell > 0 && attemptedDirection is not null;

    private static CellOffset ResolveBumpOffset(RobotDirection direction) => direction switch
    {
        RobotDirection.Up => new CellOffset(0, -1),
        RobotDirection.Down => new CellOffset(0, 1),
        RobotDirection.Left => new CellOffset(-1, 0),
        RobotDirection.Right => new CellOffset(1, 0),
        _ => new CellOffset(0, 0)
    };

    private void EnqueueMove(Cell target, RobotDirection direction)
    {
        _pendingMoves.Enqueue(new PendingMove(target, direction));

        if (_isPumpRunning)
            return;

        _pumpCancellation?.Dispose();
        _pumpCancellation = new CancellationTokenSource();
        _isPumpRunning = true;

        int generation = ++_pumpGeneration;
        _ = PlayPendingMovesAsync(generation, _pumpCancellation.Token);
    }

    // Ходы проигрываются строго по одному: иначе следующая анимация начинается
    // с середины предыдущей и робот «срезает» угол по диагонали.
    private async Task PlayPendingMovesAsync(int generation, CancellationToken cancellationToken)
    {
        try
        {
            while (true)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (!_pendingMoves.TryDequeue(out PendingMove pendingMove))
                    break;

                _robotDirection = pendingMove.Direction;
                _isLaggy = false;
                UpdateRobotSprite();

                await AnimateMoveAsync(pendingMove.Target, cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            if (generation == _pumpGeneration)
                _isPumpRunning = false;
        }
    }

    private async Task AnimateMoveAsync(Cell target, CancellationToken cancellationToken)
    {
        Cell from = _animationTarget;
        _renderPosition = new RenderPosition(from.Column, from.Row);
        _animationTarget = target;

        MapLayout layout = CalculateLayout(Bounds.Size);
        if (layout.CellSize <= 0)
        {
            _renderPosition = new RenderPosition(target.Column, target.Row);
            ArrangeRobot(Bounds.Size);
            return;
        }

        ArrangeRobot(Bounds.Size);

        PixelOffset offset = layout.Offset;
        double cell = layout.CellSize;
        double fromX = offset.X + from.Column * cell;
        double fromY = offset.Y + from.Row * cell;
        double toX = offset.X + target.Column * cell;
        double toY = offset.Y + target.Row * cell;

        TranslateTransform transform = new TranslateTransform();
        RobotImage.RenderTransform = transform;

        Animation animation = new Animation
        {
            Duration = TimeSpan.FromSeconds(Math.Max(0, MoveStepSeconds)),
            Easing = new CubicEaseOut(),
            FillMode = FillMode.Forward,
            Children =
            {
                new KeyFrame
                {
                    Cue = new Cue(0.0),
                    Setters =
                    {
                        new Setter(TranslateTransform.XProperty, 0.0),
                        new Setter(TranslateTransform.YProperty, 0.0)
                    }
                },
                new KeyFrame
                {
                    Cue = new Cue(1.0),
                    Setters =
                    {
                        new Setter(TranslateTransform.XProperty, toX - fromX),
                        new Setter(TranslateTransform.YProperty, toY - fromY)
                    }
                }
            }
        };

        try
        {
            await animation.RunAsync(RobotImage, cancellationToken);
        }
        finally
        {
            if (!cancellationToken.IsCancellationRequested)
            {
                _renderPosition = new RenderPosition(target.Column, target.Row);
                _animationTarget = target;
                RobotImage.RenderTransform = null;
                ArrangeRobot(Bounds.Size);
            }
        }
    }

    private void StopMoves()
    {
        _pumpGeneration++;
        _pendingMoves.Clear();

        _pumpCancellation?.Cancel();
        _pumpCancellation?.Dispose();
        _pumpCancellation = null;
        _isPumpRunning = false;

        RobotImage.RenderTransform = null;
    }

    private void CancelCollisionAnimation()
    {
        _collisionCancellation?.Cancel();
        _collisionCancellation?.Dispose();
        _collisionCancellation = null;
    }

    private void CancelFlashAnimation()
    {
        _flashCancellation?.Cancel();
        _flashCancellation?.Dispose();
        _flashCancellation = null;
        FlashOverlay.IsVisible = false;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        int columns = _map?.Width ?? 0;
        int rows = _map?.Height ?? 0;
        if (IsMapEmpty(columns, rows))
            return default;

        double totalColumns = columns + MarginUnits.Left + MarginUnits.Right;
        double totalRows = rows + MarginUnits.Top + MarginUnits.Bottom;

        double cell = FixedCellSize > 0
            ? FixedCellSize
            : CalculateAutoCellSize(availableSize, totalColumns, totalRows);

        ApplyChildSizes(cell);
        base.MeasureOverride(availableSize);

        return new Size(totalColumns * cell, totalRows * cell);
    }

    private static double CalculateAutoCellSize(Size availableSize, double totalColumns, double totalRows)
    {
        double widthPerCell = HasUsableDimension(availableSize.Width)
            ? availableSize.Width / totalColumns
            : FallbackCellSize;

        double heightPerCell = HasUsableDimension(availableSize.Height)
            ? availableSize.Height / totalRows
            : FallbackCellSize;

        return Math.Clamp(Math.Min(widthPerCell, heightPerCell), MinCellSize, MaxCellSize);
    }

    private static bool IsMapEmpty(int columns, int rows)
        => columns == 0 || rows == 0;

    private static bool HasUsableDimension(double value)
        => double.IsFinite(value) && value > 0;

    private static bool HasPositiveSize(Size size)
        => size.Width > 0 && size.Height > 0;

    private static bool HasPositiveSize(Rect rect)
        => rect.Width > 0 && rect.Height > 0;

    private void ApplyChildSizes(double cell)
    {
        double robotCell = cell * RobotScale;
        RobotImage.Width = robotCell;
        RobotImage.Height = robotCell;
        FlashOverlay.Width = cell;
        FlashOverlay.Height = cell;
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        ArrangeRobot(finalSize);
        return base.ArrangeOverride(finalSize);
    }

    public override void Render(DrawingContext context)
    {
        Size size = Bounds.Size;
        context.DrawRectangle(SeaBrush ?? Brush("MapBackgroundBrush"), null, new Rect(size));

        int columns = _map?.Width ?? 0;
        int rows = _map?.Height ?? 0;
        if (IsMapEmpty(columns, rows))
            return;

        MapLayout layout = CalculateLayout(size);
        if (layout.CellSize <= 0)
            return;

        MapBrushes brushes = ResolveMapBrushes();
        List<CellRenderData> cells = BuildCellRenderData(rows, columns, layout.Offset, layout.CellSize);

        for (int index = 0; index < cells.Count; index++)
            RenderPoint(context, cells, index, layout.CellSize, brushes);
    }

    private List<CellRenderData> BuildCellRenderData(int rows, int columns, PixelOffset offset, double cell)
    {
        List<CellRenderData> cells = new List<CellRenderData>(rows * columns);

        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                Cell cellPosition = new Cell(column, row);
                _points.TryGetValue(cellPosition, out GamePoint? point);

                Rect cellRect = CreatePixelSnappedCellRect(cellPosition, offset, cell);
                Rect borderRect = cellRect.Deflate(CellMargin(point));
                if (!HasPositiveSize(borderRect))
                    continue;

                CornerRadius cornerRadius = CellCornerRadius(point);
                RoundedRect roundedBorderRect = new RoundedRect(borderRect, cornerRadius);
                Rect contentRect = borderRect.Deflate(CellBorderThickness);

                cells.Add(new CellRenderData(cellPosition, point, borderRect, cornerRadius, roundedBorderRect, contentRect));
            }
        }

        return cells;
    }

    private static Rect CreatePixelSnappedCellRect(Cell cellPosition, PixelOffset offset, double cell)
    {
        double left = Math.Round(offset.X + cellPosition.Column * cell);
        double right = Math.Round(offset.X + (cellPosition.Column + 1) * cell);
        double top = Math.Round(offset.Y + cellPosition.Row * cell);
        double bottom = Math.Round(offset.Y + (cellPosition.Row + 1) * cell);

        return new Rect(left, top, right - left, bottom - top);
    }

    // Клетка рисуется напрямую в DrawingContext.
    private void RenderPoint(DrawingContext context, IReadOnlyList<CellRenderData> cells, int index, double cell, MapBrushes brushes)
    {
        CellRenderData cellData = cells[index];
        Geometry? overlapClip = BuildExcludedOverlapGeometry(cells, index);

        if (overlapClip is null)
        {
            RenderPointCore(context, cellData, cell, brushes);
            return;
        }

        // Вычитаем перекрывающие верхние клетки, чтобы полупрозрачные цвета не смешивались дважды.
        using (context.PushGeometryClip(overlapClip))
            RenderPointCore(context, cellData, cell, brushes);
    }

    private void RenderPointCore(DrawingContext context, CellRenderData cellData, double cell, MapBrushes brushes)
    {
        using (context.PushClip(cellData.RoundedBorderRect))
        {
            DrawCellBackground(context, cellData.Point, cellData.BorderRect);
            DrawGoalIfNeeded(context, cellData.Point, cellData.ContentRect, brushes);
            DrawPaintedCellIfNeeded(context, cellData.Position, cellData.Point, cellData.BorderRect, brushes);
            DrawWallsIfNeeded(context, cellData.Point, cellData.BorderRect, brushes);
            DrawRequireMarkIfNeeded(context, cellData.Point, cellData.BorderRect, cellData.ContentRect, brushes);
            DrawCoinIfNeeded(context, cellData.Position, cellData.Point, cellData.ContentRect, cell);
        }

        DrawCellBorder(context, cellData.Point, cellData.RoundedBorderRect, brushes);
    }

    private static Geometry? BuildExcludedOverlapGeometry(IReadOnlyList<CellRenderData> cells, int index)
    {
        CellRenderData current = cells[index];
        Geometry? clipped = null;

        for (int otherIndex = index + 1; otherIndex < cells.Count; otherIndex++)
        {
            CellRenderData other = cells[otherIndex];
            if (!Overlaps(current.BorderRect, other.BorderRect))
                continue;

            clipped ??= CreateRoundedRectGeometry(current.BorderRect, current.CornerRadius);
            Geometry otherGeometry = CreateRoundedRectGeometry(other.BorderRect, other.CornerRadius);
            clipped = new CombinedGeometry(GeometryCombineMode.Exclude, clipped, otherGeometry);
        }

        return clipped;
    }

    private static bool Overlaps(Rect first, Rect second)
        => first.Left < second.Right
           && first.Right > second.Left
           && first.Top < second.Bottom
           && first.Bottom > second.Top;

    private static Geometry CreateRoundedRectGeometry(Rect rect, CornerRadius cornerRadius)
    {
        if (HasZeroCornerRadius(cornerRadius))
            return new RectangleGeometry(rect);

        if (HasUniformCornerRadius(cornerRadius))
            return new RectangleGeometry(rect, cornerRadius.TopLeft, cornerRadius.TopLeft);

        double maxRadius = Math.Min(rect.Width, rect.Height) / 2.0;
        double topLeft = Math.Clamp(cornerRadius.TopLeft, 0, maxRadius);
        double topRight = Math.Clamp(cornerRadius.TopRight, 0, maxRadius);
        double bottomRight = Math.Clamp(cornerRadius.BottomRight, 0, maxRadius);
        double bottomLeft = Math.Clamp(cornerRadius.BottomLeft, 0, maxRadius);

        StreamGeometry geometry = new StreamGeometry();
        using (StreamGeometryContext geometryContext = geometry.Open())
        {
            geometryContext.BeginFigure(new Point(rect.Left + topLeft, rect.Top), true);
            geometryContext.LineTo(new Point(rect.Right - topRight, rect.Top));
            AppendCornerArc(geometryContext, new Point(rect.Right, rect.Top + topRight), topRight);
            geometryContext.LineTo(new Point(rect.Right, rect.Bottom - bottomRight));
            AppendCornerArc(geometryContext, new Point(rect.Right - bottomRight, rect.Bottom), bottomRight);
            geometryContext.LineTo(new Point(rect.Left + bottomLeft, rect.Bottom));
            AppendCornerArc(geometryContext, new Point(rect.Left, rect.Bottom - bottomLeft), bottomLeft);
            geometryContext.LineTo(new Point(rect.Left, rect.Top + topLeft));
            AppendCornerArc(geometryContext, new Point(rect.Left + topLeft, rect.Top), topLeft);
            geometryContext.EndFigure(true);
        }

        return geometry;
    }

    private static void AppendCornerArc(StreamGeometryContext geometryContext, Point endPoint, double radius)
    {
        if (radius <= 0)
            return;

        geometryContext.ArcTo(endPoint, new Size(radius, radius), 0, false, SweepDirection.Clockwise);
    }

    private static bool HasZeroCornerRadius(CornerRadius cornerRadius)
        => cornerRadius.TopLeft <= 0
           && cornerRadius.TopRight <= 0
           && cornerRadius.BottomRight <= 0
           && cornerRadius.BottomLeft <= 0;

    private static bool HasUniformCornerRadius(CornerRadius cornerRadius)
        => cornerRadius.TopLeft == cornerRadius.TopRight
           && cornerRadius.TopLeft == cornerRadius.BottomRight
           && cornerRadius.TopLeft == cornerRadius.BottomLeft;

    private static void DrawCellBackground(DrawingContext context, GamePoint? point, Rect borderRect)
    {
        IBrush? backgroundBrush = BrushFromHex(point?.CustomCoreBackgroundHex);
        if (backgroundBrush is not null)
            context.DrawRectangle(backgroundBrush, null, borderRect);
    }

    private static void DrawGoalIfNeeded(DrawingContext context, GamePoint? point, Rect contentRect, MapBrushes brushes)
    {
        if (!IsGoalCell(point))
            return;

        IBrush firstBrush = BrushFromHex(point!.CustomGoalFirstColorHex) ?? brushes.GoalFirst;
        IBrush secondBrush = BrushFromHex(point.CustomGoalSecondColorHex) ?? brushes.GoalSecond;
        DrawGoal(context, contentRect, firstBrush, secondBrush);
    }

    private void DrawPaintedCellIfNeeded(
        DrawingContext context,
        Cell cellPosition,
        GamePoint? point,
        Rect borderRect,
        MapBrushes brushes)
    {
        if (!_drawnPoints.Contains(cellPosition))
            return;

        IBrush? customBrush = BrushFromHex(point?.CustomCoreDrewPointHex);
        if (customBrush is not null)
        {
            context.DrawRectangle(customBrush, null, borderRect);
            return;
        }

        using (context.PushOpacity(DefaultDrawnOpacity))
            context.DrawRectangle(brushes.Painted, null, borderRect);
    }

    private static void DrawWallsIfNeeded(DrawingContext context, GamePoint? point, Rect borderRect, MapBrushes brushes)
    {
        if (!HasWalls(point))
            return;

        IBrush wallBrush = BrushFromHex(point!.CustomWallOnPointHex) ?? brushes.Wall;
        IBrush? wallBorderBrush = BrushFromHex(point.CustomWallBorderOnPointHex);
        IPen? wallBorderPen = wallBorderBrush is not null ? new Pen(wallBorderBrush, CellBorderThickness) : null;

        if (point.WallType == RobotWallType.Full)
        {
            context.DrawRectangle(wallBrush, wallBorderPen, borderRect);
            return;
        }

        CellWalls walls = ResolveWalls(point.WallType);
        double wallWidth = borderRect.Width * WallThicknessFactor;
        double wallHeight = borderRect.Height * WallThicknessFactor;

        if (walls.Top)
            context.DrawRectangle(wallBrush, wallBorderPen, new Rect(borderRect.X, borderRect.Y, borderRect.Width, wallHeight));
        if (walls.Bottom)
            context.DrawRectangle(wallBrush, wallBorderPen, new Rect(borderRect.X, borderRect.Bottom - wallHeight, borderRect.Width, wallHeight));
        if (walls.Left)
            context.DrawRectangle(wallBrush, wallBorderPen, new Rect(borderRect.X, borderRect.Y, wallWidth, borderRect.Height));
        if (walls.Right)
            context.DrawRectangle(wallBrush, wallBorderPen, new Rect(borderRect.Right - wallWidth, borderRect.Y, wallWidth, borderRect.Height));
    }

    private static void DrawRequireMarkIfNeeded(
        DrawingContext context,
        GamePoint? point,
        Rect borderRect,
        Rect contentRect,
        MapBrushes brushes)
    {
        if (!ShouldDrawRequireMark(point, contentRect))
            return;

        double fraction = point!.RequireDrawMarkSize ?? DefaultRequireDrawMarkFraction;
        double markWidth = borderRect.Width * fraction;
        double markHeight = borderRect.Height * fraction;
        if (!HasPositiveDimensions(markWidth, markHeight))
            return;

        double scaleX = markWidth / RequireDrawMarkCanvasSize;
        double scaleY = markHeight / RequireDrawMarkCanvasSize;
        double left = contentRect.Center.X - markWidth / 2.0;
        double top = contentRect.Center.Y - markHeight / 2.0;
        double insetX = scaleX * RequireDrawMarkInset;
        double insetY = scaleY * RequireDrawMarkInset;
        double baseThickness = point.RequireDrawMarkThickness ?? DefaultRequireDrawMarkThickness;
        double scaledThickness = baseThickness * Math.Min(scaleX, scaleY);

        Pen pen = new Pen(brushes.RequireDraw, scaledThickness, lineCap: PenLineCap.Round);
        Point topLeft = new Point(left + insetX, top + insetY);
        Point bottomRight = new Point(left + markWidth - insetX, top + markHeight - insetY);
        Point topRight = new Point(left + markWidth - insetX, top + insetY);
        Point bottomLeft = new Point(left + insetX, top + markHeight - insetY);

        context.DrawLine(pen, topLeft, bottomRight);
        context.DrawLine(pen, topRight, bottomLeft);
    }

    private void DrawCoinIfNeeded(
        DrawingContext context,
        Cell cellPosition,
        GamePoint? point,
        Rect contentRect,
        double cell)
    {
        if (!ShouldDrawCoin(point, _coin, cellPosition, _hiddenCoins))
            return;

        DrawCoin(context, contentRect, cell);
    }

    private static void DrawCellBorder(DrawingContext context, GamePoint? point, RoundedRect roundedBorderRect, MapBrushes brushes)
    {
        if (!IsBorderVisible(point))
            return;

        IBrush? customBorderBrush = BrushFromHex(point?.CustomBorderHex);
        IPen borderPen = customBorderBrush is not null
            ? new Pen(customBorderBrush, CellBorderThickness)
            : brushes.BorderPen;

        context.DrawRectangle(null, borderPen, roundedBorderRect);
    }

    private static void DrawGoal(DrawingContext context, Rect contentRect, IBrush first, IBrush second)
    {
        double cellWidth = contentRect.Width / GoalCellsPerSide;
        double cellHeight = contentRect.Height / GoalCellsPerSide;
        if (!HasPositiveDimensions(cellWidth, cellHeight))
            return;

        for (int row = 0; row < GoalCellsPerSide; row++)
            DrawGoalRow(context, row, contentRect.X, contentRect.Y + row * cellHeight, cellWidth, cellHeight, first, second);
    }

    private static void DrawGoalRow(
        DrawingContext context,
        int row,
        double startX,
        double startY,
        double cellWidth,
        double cellHeight,
        IBrush first,
        IBrush second)
    {
        for (int column = 0; column < GoalCellsPerSide; column++)
        {
            IBrush brush = (column + row) % 2 == 0 ? first : second;
            Rect rect = new Rect(startX + column * cellWidth, startY, cellWidth, cellHeight);
            context.DrawRectangle(brush, null, rect);
        }
    }

    private void DrawCoin(DrawingContext context, Rect contentRect, double cell)
    {
        if (_coin is null)
            return;

        double coinSize = cell * CoinSizeFactor;
        Rect rect = new Rect(
            contentRect.Center.X - coinSize / 2.0,
            contentRect.Center.Y - coinSize / 2.0,
            coinSize,
            coinSize);

        context.DrawImage(_coin, rect);
    }

    private static bool IsGoalCell(GamePoint? point)
        => point is not null && point.IsGoal;

    private static bool HasWalls(GamePoint? point)
        => point is not null && point.WallType != RobotWallType.None;

    private static bool ShouldDrawRequireMark(GamePoint? point, Rect contentRect)
        => point is not null && point.RequireDraw && HasPositiveSize(contentRect);

    private static bool ShouldDrawCoin(GamePoint? point, IImage? coin, Cell cellPosition, HashSet<Cell> hiddenCoins)
        => point is not null && point.HasCoin && coin is not null && !hiddenCoins.Contains(cellPosition);

    private static bool IsBorderVisible(GamePoint? point)
        => point?.CustomBorderVisible ?? true;

    private static bool HasPositiveDimensions(double width, double height)
        => width > 0 && height > 0;

    private static CellWalls ResolveWalls(RobotWallType wallType) => new CellWalls(
        HasTopWall(wallType),
        HasBottomWall(wallType),
        HasLeftWall(wallType),
        HasRightWall(wallType));

    private static bool HasTopWall(RobotWallType wallType)
        => wallType is RobotWallType.Top
            or RobotWallType.TopBottom
            or RobotWallType.TopLeft
            or RobotWallType.TopRight
            or RobotWallType.TopBottomLeft
            or RobotWallType.TopBottomRight
            or RobotWallType.TopLeftRight
            or RobotWallType.Full;

    private static bool HasBottomWall(RobotWallType wallType)
        => wallType is RobotWallType.Bottom
            or RobotWallType.TopBottom
            or RobotWallType.BottomLeft
            or RobotWallType.BottomRight
            or RobotWallType.TopBottomLeft
            or RobotWallType.TopBottomRight
            or RobotWallType.BottomLeftRight
            or RobotWallType.Full;

    private static bool HasLeftWall(RobotWallType wallType)
        => wallType is RobotWallType.Left
            or RobotWallType.TopLeft
            or RobotWallType.BottomLeft
            or RobotWallType.LeftRight
            or RobotWallType.TopBottomLeft
            or RobotWallType.TopLeftRight
            or RobotWallType.BottomLeftRight
            or RobotWallType.Full;

    private static bool HasRightWall(RobotWallType wallType)
        => wallType is RobotWallType.Right
            or RobotWallType.TopRight
            or RobotWallType.BottomRight
            or RobotWallType.LeftRight
            or RobotWallType.TopBottomRight
            or RobotWallType.TopLeftRight
            or RobotWallType.BottomLeftRight
            or RobotWallType.Full;

    private static Thickness CellMargin(GamePoint? point)
    {
        if (point is null)
            return default;

        return new Thickness(
            point.CustomBorderMarginLeft ?? 0,
            point.CustomBorderMarginTop ?? 0,
            point.CustomBorderMarginRight ?? 0,
            point.CustomBorderMarginBottom ?? 0);
    }

    private static CornerRadius CellCornerRadius(GamePoint? point)
    {
        if (point is null)
            return default;

        return new CornerRadius(
            point.CustomBorderRadiusLeftTop ?? 0,
            point.CustomBorderRadiusRightTop ?? 0,
            point.CustomBorderRadiusRightBottom ?? 0,
            point.CustomBorderRadiusLeftBottom ?? 0);
    }

    private MapBrushes ResolveMapBrushes()
    {
        IBrush border = Brush("MapPointBorderBrush");

        return new MapBrushes(
            PaintedBrush ?? Brush("MapPaintedCellBrush"),
            Brush("MapWallBrush"),
            Brush("MapRequireDrawBrush"),
            Brush("GoalColor1Brush"),
            Brush("GoalColor2Brush"),
            new Pen(border, CellBorderThickness));
    }

    private static IBrush? BrushFromHex(string? hex)
    {
        if (string.IsNullOrWhiteSpace(hex))
            return null;

        return Color.TryParse(hex, out Color color)
            ? new SolidColorBrush(color)
            : null;
    }

    private static IBrush Brush(string key)
    {
        if (Application.Current is null)
            return Brushes.Transparent;

        if (!Application.Current.Resources.TryGetResource(key, null, out object? resource))
            return Brushes.Transparent;

        return resource as IBrush ?? Brushes.Transparent;
    }

    private void ArrangeRobot(Size finalSize)
    {
        if (!HasPositiveSize(finalSize))
            return;

        MapLayout layout = CalculateLayout(finalSize);
        if (layout.CellSize <= 0)
            return;

        PixelOffset offset = layout.Offset;
        double cell = layout.CellSize;

        double robotCell = cell * RobotScale;
        double robotInset = (cell - robotCell) / 2.0;

        RobotImage.Width = robotCell;
        RobotImage.Height = robotCell;
        Canvas.SetLeft(RobotImage, offset.X + _renderPosition.Column * cell + robotInset);
        Canvas.SetTop(RobotImage, offset.Y + _renderPosition.Row * cell + robotInset);

        if (FlashOverlay.IsVisible)
        {
            FlashOverlay.Width = cell;
            FlashOverlay.Height = cell;
            Canvas.SetLeft(FlashOverlay, offset.X + _flashCell.Column * cell);
            Canvas.SetTop(FlashOverlay, offset.Y + _flashCell.Row * cell);
        }
    }

    public void ResetView()
    {
        Zoom = 1.0;
        PanOffset = new PixelOffset(0, 0);
    }

    private MapLayout CalculateLayout(Size size)
    {
        int columns = _map?.Width ?? 0;
        int rows = _map?.Height ?? 0;
        if (IsMapEmpty(columns, rows))
            return new MapLayout(new PixelOffset(0, 0), 0);

        double totalColumns = columns + MarginUnits.Left + MarginUnits.Right;
        double totalRows = rows + MarginUnits.Top + MarginUnits.Bottom;

        double baseCell = FixedCellSize > 0
            ? FixedCellSize
            : Math.Clamp(Math.Min(size.Width / totalColumns, size.Height / totalRows), MinCellSize, MaxCellSize);

        double zoom = HasUsableDimension(Zoom) ? Zoom : 1.0;
        double cell = baseCell * zoom;

        double contentWidth = cell * totalColumns;
        double contentHeight = cell * totalRows;

        double offsetX = (size.Width - contentWidth) / 2.0 + cell * MarginUnits.Left + PanOffset.X;
        double offsetY = (size.Height - contentHeight) / 2.0 + cell * MarginUnits.Top + PanOffset.Y;

        return new MapLayout(new PixelOffset(offsetX, offsetY), cell);
    }

    private void UpdateRobotSprite()
    {
        if (_isDead)
            return;

        RobotImage.Source = _isLaggy
            ? LaggyFor(_robotDirection)
            : SpriteFor(_robotDirection);

        RobotImage.IsVisible = true;
    }

    private IImage? SpriteFor(RobotDirection robotDirection) => robotDirection switch
    {
        RobotDirection.Up => _back,
        RobotDirection.Down => _front,
        RobotDirection.Left => _left,
        RobotDirection.Right => _right,
        _ => _front
    };

    private IImage? LaggyFor(RobotDirection robotDirection) => robotDirection switch
    {
        RobotDirection.Up => _backLaggy,
        RobotDirection.Down => _frontLaggy,
        RobotDirection.Left => _leftLaggy,
        RobotDirection.Right => _rightLaggy,
        _ => _frontLaggy
    };

    private void RunOnUiThread(System.Action action)
    {
        if (Dispatcher.UIThread.CheckAccess())
        {
            action();
            InvalidateVisual();
        }
        else
        {
            Dispatcher.UIThread.Post(() =>
            {
                action();
                InvalidateVisual();
            });
        }
    }

    private async Task RunFlashAnimationAsync(Animation animation, CancellationToken cancellationToken)
    {
        try
        {
            await animation.RunAsync(FlashOverlay, cancellationToken);
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            if (!cancellationToken.IsCancellationRequested)
                FlashOverlay.IsVisible = false;
        }
    }
}

internal sealed record MapBrushes(
    IBrush Painted,
    IBrush Wall,
    IBrush RequireDraw,
    IBrush GoalFirst,
    IBrush GoalSecond,
    IPen BorderPen);

internal readonly record struct CellRenderData(
    Cell Position,
    GamePoint? Point,
    Rect BorderRect,
    CornerRadius CornerRadius,
    RoundedRect RoundedBorderRect,
    Rect ContentRect);
