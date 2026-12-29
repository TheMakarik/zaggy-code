namespace ZaggyCode.Avalonia.ViewModels.Common.Records;

public sealed partial class SelectionPopupItem(object? value) : ReactiveObject
{
    public object? Value { get; } = value;

    public string Text { get; } = value?.ToString() ?? string.Empty;

    public ICommand? SelectCommand { get; init; }

    [Reactive] private bool _isSelected;
}
