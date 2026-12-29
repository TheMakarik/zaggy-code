using Avalonia.Input.Platform;

namespace ZaggyCode.Avalonia.Views;

public partial class MainWindow : ReactiveWindow<MainWindowViewModel>
{
    private RowDefinition[]? _savedRowDefinitions = null;
    private readonly Dictionary<object, int> _originalRows = [];
    private bool _isMaximized = false;
    private readonly ScriptCommandLineSession _terminalSession = new ScriptCommandLineSession();
    private RobotGameEditorProxy? _editorProxy;
    private RobotGameTerminalProxy? _terminalProxy;
    private RobotGameMapProxy? _mapProxy;
    private TextMate.Installation? _textMateInstallation;
    private RegistryOptions? _textMateRegistryOptions;
    private IDisposable? _languageHighlightingSubscription;

    public MainWindow()
    {
        InitializeComponent();

        HeaderBar.PointerPressed += (_, e) =>
        {
            if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
                return;

            // Нажатия на пункты меню приходят сюда из попапа по логическому дереву.
            // Без этой проверки BeginMoveDrag перехватывает клик и пункты меню не срабатывают.
            if (IsInteractiveControl(e.Source))
                return;

            BeginMoveDrag(e);
        };

        MinimizeButton.Click += (_, __) => WindowState = WindowState.Minimized;
        MaximizeButton.Click += (_, __) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        CloseButton.Click += (_, __) => Close();

        PropertyChanged += (_, args) =>
        {
            if (args.Property.Name == nameof(WindowState))
            {
                MaximizeIcon.Kind = WindowState == WindowState.Maximized
                    ? Material.Icons.MaterialIconKind.WindowRestore
                    : Material.Icons.MaterialIconKind.WindowMaximize;
            }
        };

        Terminal.CurrentSession = _terminalSession;

        var backspaceGesture = new KeyGesture(Key.Back);
        DeleteSelectionMenuItem.InputGesture = backspaceGesture;
        CompactDeleteSelectionMenuItem.InputGesture = backspaceGesture;
        EditorDeleteContextMenuItem.InputGesture = backspaceGesture;

        Terminal.PropertyChanged += (_, args) =>
        {
            if (ShouldMaximizeTerminal(args.Property.Name))
                MaximizeTerminalArea();
        };

        this.DataContextChanged += (_, __) => OnDataContextChanged();
    }

    private void OnDataContextChanged()
    {
        Debug.Assert(ViewModel is not null);

        ObserveSettingsStorages();

        var icon = ViewModel.AppIconPath;
        this.Icon = new WindowIcon(new Bitmap(icon));

        CodeThemeMenu.InvalidateVisual();

        ViewModel.ViewSettings.PropertyChanged += OnViewSettingsPropertyChanged;
        Dispatcher.UIThread.Post(ApplyCodeMapOrder);

        AttachGameProxies();
        AttachFooterStatus();
        RegisterInteractionHandlers();

        _languageHighlightingSubscription?.Dispose();
        _languageHighlightingSubscription = ViewModel
            .WhenAnyValue(vm => vm.SelectedLanguage)
            .Subscribe(ApplyLanguageHighlighting);
    }

    private void OnViewSettingsPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ViewSettings.SwapCodeAndMap))
            ApplyCodeMapOrder();
    }

    private void ApplyCodeMapOrder()
    {
        if (ViewModel is null)
            return;

        var columnDefinitions = CodeMapGrid.ColumnDefinitions;

        if (columnDefinitions.Count < 3)
            return;

        var isSwapped = ViewModel.ViewSettings.SwapCodeAndMap;

        var newCodeColumn = isSwapped ? 2 : 0;
        var newMapColumn = isSwapped ? 0 : 2;

        if (newCodeColumn == _codeColumn && newMapColumn == _mapColumn)
            return;

        // Пропорции панелей сохраняем: каждая переезжает со своей текущей шириной.
        var codeWidth = columnDefinitions[_codeColumn].Width;
        var mapWidth = columnDefinitions[_mapColumn].Width;

        _codeColumn = newCodeColumn;
        _mapColumn = newMapColumn;

        Grid.SetColumn(CodePanel, _codeColumn);
        Grid.SetColumn(MapPanel, _mapColumn);

        columnDefinitions[_codeColumn].Width = codeWidth;
        columnDefinitions[_mapColumn].Width = mapWidth;

    }

    private void AttachFooterStatus()
    {
        if (FooterStatusHost.Content is not null)
            return;

        FooterStatusHost.Content = new BackgroundTasksControl();
    }

    private void AttachGameProxies()
    {
        _editorProxy = App.Services.GetRequiredService<RobotGameEditorProxy>();
        _editorProxy.Attach(Editor);

        _terminalProxy = App.Services.GetRequiredService<RobotGameTerminalProxy>();
        _terminalProxy.Attach(_terminalSession);

        _mapProxy = App.Services.GetRequiredService<RobotGameMapProxy>();
        _mapProxy.Attach(GameMapView.Map);
    }

    private async Task ApplyAppThemeAsync(string themeName)
    {
        if (App.Services.GetRequiredService<IThemeApplier>() is not { } applier)
            return;

        try
        {
            await applier.ApplyThemeAsync(themeName);
        }
        catch (Exception e)
        {
            Log.Logger.Error(e, "Не удалось применить тему приложения {Theme}", themeName);
        }
    }

    private void RegisterInteractionHandlers()
    {
        ViewModel!.GetCodeToExecute.RegisterHandler(context =>
            Dispatcher.Invoke(() => context.SetOutput(Editor.Text)));

        ViewModel.GetSelectedCode.RegisterHandler(context =>
            context.SetOutput(Editor.SelectedText));

        ViewModel.GetTerminalStreams.RegisterHandler(context =>
            context.SetOutput((_terminalProxy!.Input, _terminalProxy!.Output)));

        ViewModel.OpenSettings.RegisterHandler(async context =>
        {
            var settingsWindow = new SettingsWindow { DataContext = context.Input };
            await settingsWindow.ShowDialogDimmedAsync(this);
            context.SetOutput(Unit.Default);
        });

        ViewModel.OpenAbout.RegisterHandler(async context =>
        {
            var aboutWindow = new AboutWindow();
            await aboutWindow.ShowDialogDimmedAsync(this);
            context.SetOutput(Unit.Default);
        });

        ViewModel.NotImplementedOccurred.RegisterHandler(async context =>
        {
            var notImplementedWindow = new NotImplementedWindow();
            await notImplementedWindow.ShowDialogDimmedAsync(this);
            context.SetOutput(Unit.Default);
        });

        ViewModel.ShowToast.RegisterHandler(context =>
        {
            ShowToast(context.Input);
            context.SetOutput(Unit.Default);
        });

        SettingsToast.Dismissed += (_, _) => ViewModel?.FlushViewSettings();

        ViewModel.ResetMap.RegisterHandler(context =>
        {
            Dispatcher.Invoke(() => GameMapView.Reset());
            context.SetOutput(Unit.Default);
        });

        ViewModel.ConcludeRun.RegisterHandler(context =>
        {
            Dispatcher.Invoke(() => GameMapView.Reset());
            context.SetOutput(Unit.Default);
        });

        ViewModel.ClearTerminalContent.RegisterHandler(context =>
        {
            Terminal.Clear();
            context.SetOutput(Unit.Default);
        });

        ViewModel.StopCodeExecution.RegisterHandler(context =>
        {
            Debug.Assert(_editorProxy is not null);
            _editorProxy!.SetCurrentExecutionLine(0);
            context.SetOutput(Unit.Default);
        });

        ViewModel.ResizeGridToMax.RegisterHandler(context =>
        {
            MaximizeTerminalArea();
            context.SetOutput(Unit.Default);
        });

        ViewModel.BackGridToNormal.RegisterHandler(context =>
        {
            RestoreGridArea();
            context.SetOutput(Unit.Default);
        });
    }

    private void EditorCut_Click(object? sender, RoutedEventArgs e) => Editor.Cut();

    private void EditorCopy_Click(object? sender, RoutedEventArgs e) => Editor.Copy();

    private void EditorPaste_Click(object? sender, RoutedEventArgs e) => Editor.Paste();

    private void EditorDeleteSelection_Click(object? sender, RoutedEventArgs e) => Editor.SelectedText = string.Empty;

    private void SaveGridState()
    {
        _originalRows.Clear();

        _savedRowDefinitions = new RowDefinition[MainContentGrid.RowDefinitions.Count];
        for (var i = 0; i < MainContentGrid.RowDefinitions.Count; i++)
        {
            _savedRowDefinitions[i] = new RowDefinition
            {
                Height = new GridLength(
                    MainContentGrid.RowDefinitions[i].Height.Value,
                    MainContentGrid.RowDefinitions[i].Height.GridUnitType
                )
            };
        }

        foreach (var child in MainContentGrid.Children)
        {
            var currentRow = Grid.GetRow(child);
            _originalRows[child] = currentRow;
        }
    }

    private void MaximizeTerminalArea()
    {
        if (_isMaximized)
            return;

        SaveGridState();

        MainContentGrid.RowDefinitions.Clear();
        MainContentGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        MainContentGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Auto) });
        MainContentGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(0, GridUnitType.Pixel) });

        foreach (var child in MainContentGrid.Children)
        {
            if (child is GridSplitter)
                Grid.SetRow(child, 1);
            else
                Grid.SetRow(child, 0);
        }

        _isMaximized = true;
        MainContentGrid.InvalidateMeasure();
    }

    private void RestoreGridArea()
    {
        if (_savedRowDefinitions is null)
            return;

        MainContentGrid.RowDefinitions.Clear();
        foreach (var rowDefinition in _savedRowDefinitions)
            MainContentGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(rowDefinition.Height.Value, rowDefinition.Height.GridUnitType) });

        foreach (var child in MainContentGrid.Children)
        {
            if (_originalRows.TryGetValue(child, out var originalRow))
                Grid.SetRow(child, originalRow < MainContentGrid.RowDefinitions.Count ? originalRow : 0);

            if (child is GridSplitter)
                child.IsVisible = true;
        }

        _savedRowDefinitions = null;
        _originalRows.Clear();
        _isMaximized = false;
        MainContentGrid.InvalidateMeasure();
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);

        InstallCodeHighlighting();
    }

    private void InstallCodeHighlighting()
    {
        if (_textMateInstallation is not null)
            return;

        var themeName = ViewModel?.CodeTheme ?? "VisualStudioDark";
        if (!Enum.TryParse<ThemeName>(themeName, out var theme))
            theme = ThemeName.VisualStudioDark;

        _textMateRegistryOptions = new RegistryOptions(theme);
        _textMateInstallation = Editor.InstallTextMate(_textMateRegistryOptions);
        ApplyLanguageHighlighting(ViewModel?.SelectedLanguage ?? Language.Python);
        _textMateInstallation.SetTheme(_textMateRegistryOptions.LoadTheme(theme));
    }

    private void ApplyLanguageHighlighting(Language language)
    {
        if (_textMateInstallation is null || _textMateRegistryOptions is null)
            return;

        var languageDefinition = _textMateRegistryOptions.GetLanguageByExtension(language.GetLanguageExtension());
        _textMateInstallation.SetGrammar(
            _textMateRegistryOptions.GetScopeByLanguageId(languageDefinition.Id));
    }

    private void ApplyCodeTheme(string themeName)
    {
        if (_textMateInstallation is null)
            return;

        if (!Enum.TryParse<ThemeName>(themeName, out var theme))
            theme = ThemeName.VisualStudioDark;

        var registryOptions = new RegistryOptions(theme);
        _textMateInstallation.SetTheme(registryOptions.LoadTheme(theme));
    }

    private static bool IsInteractiveControl(object? source)
    {
        if (source is not Visual visual)
            return false;

        return visual.FindAncestorOfType<MenuItem>() is not null
               || visual.FindAncestorOfType<Button>() is not null
               || visual.FindAncestorOfType<ComboBox>() is not null;
    }

    private bool _settingsStoragesObserved;
    private int _codeColumn;
    private int _mapColumn = 2;

    private void ObserveSettingsStorages()
    {
        if (_settingsStoragesObserved)
            return;

        _settingsStoragesObserved = true;

        var themeSettings = App.Services.GetRequiredService<ISettingsStorage<ThemeSettings>>();
        themeSettings.Value.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName != nameof(ThemeSettings.CurrentTheme))
                return;

            Dispatcher.UIThread.Post(() =>
            {
                _ = ApplyAppThemeAsync(themeSettings.Value.CurrentTheme);
                GameMapView.InvalidateVisual();
            });
        };

        var viewSettings = App.Services.GetRequiredService<ISettingsStorage<ViewSettings>>();
        viewSettings.Value.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName != nameof(ViewSettings.CodeTheme))
                return;

            Dispatcher.UIThread.Post(() => ApplyCodeTheme(viewSettings.Value.CodeTheme));
        };
    }

    private bool ShouldMaximizeTerminal(string? propertyName)
        => propertyName == nameof(Height) && Terminal.Height <= Terminal.MinHeight;

    private void ShowToast(ToastRequest request)
    {
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(() => ShowToast(request));
            return;
        }

        if (request.ShowRevertAction)
        {
            SettingsToast.Show(
                request.Message,
                new ToastAction("Отменить", ToastActionKind.Revert, ViewModel!.RevertViewSettings));
            return;
        }

        SettingsToast.Show(request.Message);
    }

}
