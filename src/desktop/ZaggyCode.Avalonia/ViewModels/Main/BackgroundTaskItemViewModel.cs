using ZaggyCode.Core.BackgroundManagement.Model;

namespace ZaggyCode.Avalonia.ViewModels.Main;

public sealed partial class BackgroundTaskItemViewModel(
    BackgroundTaskKind kind,
    string name,
    bool hasNoProgress) : ReactiveObject
{
    public BackgroundTaskKind Kind { get; } = kind;
    public string Name { get; } = name;
    public bool HasNoProgress { get; } = hasNoProgress;
    public bool IsAnimated => HasNoProgress;

    [Reactive] private string? _description;
    [Reactive] private bool _hasDescription;
    [Reactive] private double _percent = hasNoProgress ? 100 : 0;

    public void Apply(BackgroundProgressMove move)
    {
        SetDescription(move.DescriptionOfNextMove);

        if (HasNoProgress)
        {
            // Без числового прогресса полоса всегда заполнена, а движение показывает анимация.
            Percent = 100;
            return;
        }

        if (move.NewPercent is { } percent)
            Percent = Math.Clamp(percent, 0, 100);
    }

    public void SetDescription(string? description)
    {
        Description = description;
        HasDescription = !string.IsNullOrWhiteSpace(description);
    }

    public void Reset(string? description)
    {
        SetDescription(description);
        Percent = HasNoProgress ? 100 : 0;
    }
}
