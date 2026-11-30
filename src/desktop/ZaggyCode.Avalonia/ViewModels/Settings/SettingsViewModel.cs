namespace ZaggyCode.Avalonia.ViewModels.Settings;

public sealed partial class SettingsViewModel : ViewModelBase
{
    #region Reactive properties

    [Reactive] private int _selectedTabIndex;
    [Reactive] private bool _hasChanges;
    [Reactive] private bool _hasChangesAndPythonSettingsValid;

    #endregion

    private readonly ISettingStorageFacade _storageFacade;
    private readonly ThemeOptions _themeOptions;
    private readonly ILogger<SettingsViewModel> _logger;

    public GeneralSettingsViewModel GeneralSettings { get; }
    public AppearanceSettingsViewModel AppearanceSettings { get; }
    public PythonSettingsViewModel PythonSettings { get; }
    public CSharpSettingsViewModel CSharpSettings { get; }

    public Interaction<Unit, Unit> CloseSettingsInteraction { get; } = new();
    public Interaction<Unit, string?> PickThemeFileInteraction { get; } = new();

    public SettingsViewModel(
        ISettingsStorage<ViewSettings> viewStorage,
        ISettingsStorage<ThemeSettings> themeSettingsStorage,
        ISettingsStorage<PythonSettings> pythonSettingsStorage,
        ISettingsStorage<CSharpSettings> csharpSettingsStorage,
        ISettingStorageFacade storageFacade,
        IOptions<FontSizeOptions> fontSizeOptions,
        IOptions<LoadingOptions> loadingOptions,
        IThemeCatalog themeCatalog,
        IThemeCopier themeCopier,
        IThemeDeleter themeDeleter,
        IThemeEditorService themeEditor,
        IThemeCreator themeCreator,
        IThemeSearchService themeSearchService,
        IOptions<ThemeOptions> themeOptions,
        IPythonFunctionNameValidator pythonFunctionNameValidator,
        ILoggerFactory loggerFactory)
    {
        _storageFacade = storageFacade;
        _themeOptions = themeOptions.Value;
        _logger = loggerFactory.CreateLogger<SettingsViewModel>();

        GeneralSettings = new GeneralSettingsViewModel(viewStorage);

        AppearanceSettings = new AppearanceSettingsViewModel(
            viewStorage,
            themeSettingsStorage,
            fontSizeOptions,
            loadingOptions,
            themeCatalog,
            themeCopier,
            themeDeleter,
            themeEditor,
            themeCreator,
            themeSearchService,
            themeOptions,
            loggerFactory.CreateLogger<AppearanceSettingsViewModel>());
        PythonSettings = new PythonSettingsViewModel(
            pythonSettingsStorage,
            pythonFunctionNameValidator);
        CSharpSettings = new CSharpSettingsViewModel(csharpSettingsStorage);

        viewStorage.Value.PropertyChanged += (_, _) => UpdateChangeFlags();
        themeSettingsStorage.Value.PropertyChanged += (_, _) => UpdateChangeFlags();
        pythonSettingsStorage.Value.PropertyChanged += (_, _) => UpdateChangeFlags();
        csharpSettingsStorage.Value.PropertyChanged += (_, _) => UpdateChangeFlags();

        PythonSettings.WhenAnyValue(viewModel => viewModel.IsSettingsValid)
            .Subscribe(_ => UpdateChangeFlags());

        UpdateChangeFlags();
    }

    private void UpdateChangeFlags()
    {
        HasChanges = AppearanceSettings.HasChanges || PythonSettings.HasChanges || CSharpSettings.HasChanges;
        HasChangesAndPythonSettingsValid = HasChanges && PythonSettings.IsSettingsValid;
    }

    [ReactiveCommand]
    private async Task ImportThemeAsync()
    {
        var sourcePath = await PickThemeFileInteraction.Handle(Unit.Default);

        if (string.IsNullOrWhiteSpace(sourcePath))
            return;

        if (!string.Equals(Path.GetExtension(sourcePath), _themeOptions.ThemeExtensions, StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning("Импорт темы: неподдерживаемое расширение файла {path}", sourcePath);
            return;
        }

        try
        {
            Directory.CreateDirectory(_themeOptions.ExternThemesFolder);

            var targetPath = BuildImportPath(Path.GetFileName(sourcePath));
            File.Copy(sourcePath, targetPath);

            await AppearanceSettings.RefreshThemesAsync();

            var themeName = Path.GetFileNameWithoutExtension(targetPath);
            MessageBus.Current.SendMessage(new ThemeCopiedMessage($"Тема «{themeName}» импортирована"));
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Не удалось импортировать тему из {path}", sourcePath);
        }
    }

    private string BuildImportPath(string fileName)
    {
        var targetPath = Path.Join(_themeOptions.ExternThemesFolder, fileName);

        if (!File.Exists(targetPath))
            return targetPath;

        var name = Path.GetFileNameWithoutExtension(fileName);

        for (var index = 2; ; index++)
        {
            targetPath = Path.Join(_themeOptions.ExternThemesFolder, $"{name} ({index}){_themeOptions.ThemeExtensions}");

            if (!File.Exists(targetPath))
                return targetPath;
        }
    }

    [ReactiveCommand]
    private async Task SaveSettingsAsync()
    {
        _logger.LogInformation("Сохранение настроек");

        var closeOnSave = GeneralSettings.CloseSettingsOnSave;

        await _storageFacade.FlashAllAtBackground();
        UpdateChangeFlags();
        MessageBus.Current.SendMessage(new SettingsSavedMessage(closeOnSave));

        if (closeOnSave)
            await CloseSettingsInteraction.Handle(Unit.Default);
    }

    [ReactiveCommand]
    private async Task CancelSettingsAsync()
    {
        _logger.LogInformation("Отмена изменений настроек");
        await RevertAllChangesAsync();
        await CloseSettingsInteraction.Handle(Unit.Default);
    }

    public async Task RevertAllChangesAsync()
    {
        await _storageFacade.RevertAllAtBackground();
        UpdateChangeFlags();
    }

    [ReactiveCommand]
    private async Task ResetToDefaultsAsync()
    {
        await _storageFacade.ToDefaultAllAtBackground();
        UpdateChangeFlags();
        MessageBus.Current.SendMessage(new SettingsResetMessage());
    }
}
