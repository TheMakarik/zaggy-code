using Avalonia.Controls.Presenters;
using Avalonia.Data;
using Avalonia.Threading;

namespace ZaggyCode.Avalonia.Views.Controls;

public partial class WindowDimmer : ContentControl
{
    private const double DimOpacity = 0.45;
    private static readonly TimeSpan CheckInterval = TimeSpan.FromMilliseconds(150);

    private Window? _ownerWindow;
    private ISettingsStorage<ViewSettings>? _viewSettings;
    private DispatcherTimer? _timer;
    private bool _isSubscribed;

    public WindowDimmerViewModel ViewModel { get; } = new();

    public WindowDimmer()
    {
        InitializeComponent();

        AttachedToVisualTree += OnAttached;
        DetachedFromVisualTree += OnDetached;
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        if (e.NameScope.Find<Border>("DimOverlay") is not { } overlay)
            return;

        overlay.Opacity = DimOpacity;
        overlay.Bind(IsVisibleProperty, new Binding(nameof(WindowDimmerViewModel.IsDimmed)) { Source = ViewModel });
    }

    private void OnAttached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        _ownerWindow = TopLevel.GetTopLevel(this) as Window;

        _timer = new DispatcherTimer { Interval = CheckInterval };
        _timer.Tick += (_, _) => UpdateDimState();
        _timer.Start();

        UpdateDimState();
    }

    private void OnDetached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        _timer?.Stop();
        _timer = null;

        if (_viewSettings is not null && _isSubscribed)
        {
            _viewSettings.Value.PropertyChanged -= OnViewSettingsChanged;
            _isSubscribed = false;
        }

        _ownerWindow = null;
        ViewModel.IsDimmed = false;
    }

    private void OnViewSettingsChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ViewSettings.DimParentWindows))
            UpdateDimState();
    }

    private void UpdateDimState()
    {
        // TopLevel может быть ещё не доступен в момент подключения к дереву.
        _ownerWindow ??= TopLevel.GetTopLevel(this) as Window;

        if (_ownerWindow is null)
            return;

        // Сервисы доступны только после инициализации приложения, поэтому подписываемся лениво.
        _viewSettings ??= App.ServicesOrNull?.GetService<ISettingsStorage<ViewSettings>>();

        if (_viewSettings is null)
            return;

        if (!_isSubscribed)
        {
            _viewSettings.Value.PropertyChanged += OnViewSettingsChanged;
            _isSubscribed = true;
        }

        var isEnabled = _viewSettings.Value.DimParentWindows;
        var hasOwnedWindows = _ownerWindow.OwnedWindows.Any(window => window.IsVisible);

        ViewModel.IsDimmed = isEnabled && hasOwnedWindows;
    }
}
