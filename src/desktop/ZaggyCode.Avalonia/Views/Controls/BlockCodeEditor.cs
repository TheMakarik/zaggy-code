using Avalonia.Layout;

namespace ZaggyCode.Avalonia.Views.Controls;

internal abstract class BlockBase(BlockCodeEditor owner) : Control
{
    public Point? _grabbingOffset = null;
    public BlockBase? _snappingTarget = null;
    public BlockBase? _snappingRequestor = null;

    public readonly BlockCodeEditor Owner = owner;

    public abstract void BlockRender(DrawingContext context);
    public abstract Size BlockMeasure(Size availableSize);

    public abstract bool TrySnapping(Point point, out Point snappedPoint);
    public abstract void NotifySnapping(BlockBase? requestor, Point point);
    
    protected override Size MeasureOverride(Size availableSize)
    {
        return BlockMeasure(availableSize);
    }

    public override void Render(DrawingContext context)
    {
        BlockRender(context);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);

        if (_grabbingOffset == null)
        {
            _grabbingOffset = e.GetPosition(this);
            e.Pointer.Capture(this); // Keep tracking mouse even if it moves fast
        }

        _snappingRequestor = null;
        e.Handled = true;
        return;
    }


    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);

        _grabbingOffset = null;
        e.Pointer.Capture(null);

        if (_snappingTarget != null)
        {
            // TODO: Attach to parent block here
            _snappingTarget.NotifySnapping(null, default); // Clear red border on target
            _snappingTarget = null;
        }

        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (_grabbingOffset != null && Owner.Content is Canvas canvas)
        {
            Point mousePos = e.GetPosition(canvas);

            // 1. Calculate the dragged block's top-left corner first
            Point blockPos = new Point(
                mousePos.X - _grabbingOffset.Value.X,
                mousePos.Y - _grabbingOffset.Value.Y);

            // 2. Find closest target using the block's position (not raw mousePos)
            UpdateSnappingTarget(blockPos);

            // 3. Call TrySnapping on _snappingTarget (not _snappingRequestor)
            if (_snappingTarget != null && _snappingTarget.TrySnapping(blockPos, out Point snappedPoint))
            {
                blockPos = snappedPoint;
            }

            Canvas.SetLeft(this, blockPos.X);
            Canvas.SetTop(this, blockPos.Y);
        }
    }

    private void UpdateSnappingTarget(Point moveTo)
    {
        BlockBase? newTarget = Owner.FindClosestSnapTarget(this, moveTo);

        if (_snappingTarget != newTarget)
        {
            _snappingTarget?.NotifySnapping(null, moveTo);
            _snappingTarget = newTarget;
        }

        _snappingTarget?.NotifySnapping(this, moveTo);
    }
}

internal sealed class CubeBlock : BlockBase
{
    public CubeBlock(BlockCodeEditor owner) : base(owner)
    {
        Width = 100;
        Height = 100;
    }
    
    public override void BlockRender(DrawingContext context)
    {
        var rect = new Rect(0, 0, Width, Height);
        context.FillRectangle(Brushes.Blue, rect);

        if (_snappingRequestor != null)
        {
            context.DrawRectangle(new Pen(Brushes.Red, 2), new Rect(0, 0, Width, Height));
        }
        else
        {
            context.DrawRectangle(new Pen(Brushes.Black, 1), new Rect(0, 0, Width, Height));
        }
    }
    
    public override Size BlockMeasure(Size availableSize)
    {
        return new Size(Width, Height);
    }
 
    public override void NotifySnapping(BlockBase? requestor, Point point)
    {
        _snappingRequestor = requestor;
        InvalidateVisual();
    }

    public override bool TrySnapping(Point point, out Point snappedPoint)
    {
        // Snap directly below this target block (or +15, +15 from target's top-left)
        double targetX = Canvas.GetLeft(this);
        double targetY = Canvas.GetTop(this);

        snappedPoint = new Point(targetX + 25, targetY + 25);
        return true;
    }
}

internal sealed class BlockCodeEditor : ContentControl
{
    public BlockCodeEditor()
    {
        Content = new Canvas();

        AddBlock(new CubeBlock(this));
        AddBlock(new CubeBlock(this));
    }

    public void AddBlock(BlockBase block)
    {
        if (block == null)
            throw new ArgumentNullException(nameof(block));

        if (Content is not Canvas canvas)
            return;

        // Give initial coordinates so they don't overlap at (0,0)
        Canvas.SetLeft(block, canvas.Children.Count * 120);
        Canvas.SetTop(block, 20);

        canvas.Children.Add(block);
    }

    public void RemoveBlock(BlockBase block)
    {
        if (block == null)
            throw new ArgumentNullException(nameof(block));

        if (Content is Panel panel)
        {
            panel.Children.Remove(block);
        }
    }

    public BlockBase? FindClosestSnapTarget(BlockBase current, Point moveTo)
    {
        if (Content is not Panel panel)
            return null;

        BlockBase? closestBlock = null;
        double closestDistance = 70;

        foreach (var child in panel.Children)
        {
            if (child is not BlockBase block)
                continue;

            if (child == current)
                continue;

            var currentBlockPosition = moveTo;
            var childBlockPosition = block.Bounds.Position;

            var distance = Math.Sqrt(Math.Pow(childBlockPosition.X - currentBlockPosition.X, 2) + Math.Pow(childBlockPosition.Y - currentBlockPosition.Y, 2));

            if (distance < closestDistance && block.TrySnapping(moveTo, out _))
            {
                closestDistance = distance;
                closestBlock = block;
            }
        }
     
        return closestBlock;
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
    }
}
