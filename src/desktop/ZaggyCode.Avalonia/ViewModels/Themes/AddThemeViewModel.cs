using System.Text;

namespace ZaggyCode.Avalonia.ViewModels.Themes;

public sealed partial class AddThemeViewModel : ViewModelBase
{
    private const string ThemeExtension = ".zct";

    private readonly IReadOnlyCollection<string> _existingNames;
    private readonly string _themesFolder;
    private bool _isFileNameEditedByUser;
    private bool _isUpdatingFileName;

    [Reactive] private string _themeName = string.Empty;
    [Reactive] private string _fileName = string.Empty;
    [Reactive] private string? _themeNameError;
    [Reactive] private string? _fileNameError;
    [Reactive] private bool _canConfirm;

    public Interaction<NewThemeRequest?, Unit> CloseInteraction { get; } = new();
    public Interaction<Unit, string?> PickFileInteraction { get; } = new();

    public string ZaggyImagePath { get; }

    public AddThemeViewModel(IReadOnlyCollection<string> existingNames, string themesFolder, string zaggyImagePath)
    {
        _existingNames = existingNames;
        _themesFolder = themesFolder;
        ZaggyImagePath = zaggyImagePath;

        this.WhenAnyValue(viewModel => viewModel.ThemeName)
            .Subscribe(name =>
            {
                if (!_isFileNameEditedByUser)
                    SetFileName(ToSnakeCase(name));

                ValidateAll();
            });

        this.WhenAnyValue(viewModel => viewModel.FileName)
            .Subscribe(fileName =>
            {
                // Инициализация биндинга и авто-подстановка не считаются ручной правкой.
                if (!_isUpdatingFileName && fileName != ToSnakeCase(ThemeName))
                    _isFileNameEditedByUser = true;

                ValidateAll();
            });

        ValidateAll();
    }

    private void SetFileName(string fileName)
    {
        _isUpdatingFileName = true;
        FileName = fileName;
        _isUpdatingFileName = false;
    }

    private void ValidateAll()
    {
        ThemeNameError = ValidateThemeName();
        FileNameError = ValidateFileName();
        CanConfirm = ThemeNameError is null && FileNameError is null;
    }

    private string? ValidateThemeName()
    {
        var name = ThemeName.Trim();

        if (name.Length == 0)
            return "Введите название темы";

        return _existingNames.Contains(name, StringComparer.OrdinalIgnoreCase)
            ? "Тема с таким названием уже существует"
            : null;
    }

    private string? ValidateFileName()
    {
        var fileName = FileName.Trim();

        if (fileName.Length == 0)
            return "Введите имя файла";

        if (IsInvalidFileName(fileName))
            return "Такое имя файла создать нельзя";

        return File.Exists(Path.Join(_themesFolder, fileName + ThemeExtension))
            ? "Файл с таким именем уже существует"
            : null;
    }

    private static bool IsInvalidFileName(string fileName)
    {
        if (fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            return true;

        if (fileName.EndsWith(' ') || fileName.EndsWith('.'))
            return true;

        string[] reservedNames = ["CON", "PRN", "AUX", "NUL", "COM1", "COM2", "COM3", "COM4", "LPT1", "LPT2", "LPT3"];
        return reservedNames.Contains(fileName, StringComparer.OrdinalIgnoreCase);
    }

    private static string ToSnakeCase(string value)
    {
        var builder = new StringBuilder(value.Length);

        foreach (var character in value.Trim().ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(character))
                builder.Append(character);
            else if (builder.Length > 0 && builder[^1] != '_')
                builder.Append('_');
        }

        return builder.ToString().Trim('_');
    }

    public bool HasThemeNameError => ThemeNameError is not null;

    public bool HasFileNameError => FileNameError is not null;

    [ReactiveCommand]
    private async Task ImportFromFile()
    {
        var sourcePath = await PickFileInteraction.Handle(Unit.Default);

        if (string.IsNullOrWhiteSpace(sourcePath))
            return;

        if (!string.Equals(Path.GetExtension(sourcePath), ThemeExtension, StringComparison.OrdinalIgnoreCase))
            return;

        try
        {
            Directory.CreateDirectory(_themesFolder);

            var targetPath = ThemeFileImport.BuildTargetPath(
                _themesFolder,
                ThemeExtension,
                Path.GetFileName(sourcePath));

            File.Copy(sourcePath, targetPath);

            var themeName = Path.GetFileNameWithoutExtension(targetPath);
            MessageBus.Current.SendMessage(new ThemeCopiedMessage($"Тема «{themeName}» импортирована"));

            await CloseInteraction.Handle(new NewThemeRequest(themeName, themeName, IsImported: true));
        }
        catch (Exception)
        {
            MessageBus.Current.SendMessage(new ThemeCopiedMessage("Не удалось импортировать тему"));
        }
    }

    [ReactiveCommand(CanExecute = nameof(CanConfirm))]
    private async Task Confirm()
        => await CloseInteraction.Handle(new NewThemeRequest(ThemeName.Trim(), FileName.Trim()));

    [ReactiveCommand]
    private async Task Cancel()
        => await CloseInteraction.Handle(null);
}
