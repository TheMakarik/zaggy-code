using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Avalonia.Xaml.Interactivity;

namespace ZaggyCode.Avalonia.Views.Behaviors;

public sealed class HoverPopupBehavior : Behavior<Button>
{
    protected override void OnAttached()
    {
        base.OnAttached();

        if (AssociatedObject is not null)
        {
            AssociatedObject.PointerEntered += OnPointerEntered;
            AssociatedObject.PointerExited += OnPointerExited;
        }
    }

    protected override void OnDetaching()
    {
        if (AssociatedObject is not null)
        {
            AssociatedObject.PointerEntered -= OnPointerEntered;
            AssociatedObject.PointerExited -= OnPointerExited;
        }

        base.OnDetaching();
    }

    private void OnPointerEntered(object? sender, PointerEventArgs e)
        => SetPopupOpen(true);

    private void OnPointerExited(object? sender, PointerEventArgs e)
        => SetPopupOpen(false);

    private void SetPopupOpen(bool isOpen)
    {
        if (AssociatedObject is null)
            return;

        if (FindPopup(AssociatedObject) is not { } popup)
            return;

        popup.IsOpen = isOpen;
    }

    private static Popup? FindPopup(Button button)
        => button.GetVisualDescendants().OfType<Popup>().FirstOrDefault();
}
