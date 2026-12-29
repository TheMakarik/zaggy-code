# IOptions Configuration

## Биндинг конфигурации

Настройки биндятся из `appsettings.json` через `AddOptions<T>` в `Bootstrapper.cs`.

`AddOptions<T>` — собственное расширение из `src/desktop/ZaggyCode.Avalonia/Extensions/HostApplicationBuilderExtensions.cs` (файл помечен `#:NO_AI` — только чтение/разрешения `ai-permissions`):

```csharp
public static IHostApplicationBuilder AddOptions<T>(this IHostApplicationBuilder builder) where T : class
{
    builder.Services.Configure<T>(builder.Configuration.GetSection(typeof(T).Name));
    return builder;
}
```

Следствие: секция в `appsettings.json` должна называться **точно так же, как класс опций** (`typeof(T).Name`). Пример вызова в `Bootstrapper.cs`:

```csharp
builder
    .AddOptions<FontSizeOptions>()
    .AddOptions<StorageOptions>()
    .AddOptions<AboutOptions>()
    // ... остальные опции
```

Классы опций лежат рядом со своим модулем: `Core/**/Options`, `Modules/**/Options`, `Avalonia/Options`. Настройки регистрируются как `required`-свойства и получаются через `IOptions<T>` (или `Options.Create(...)` в скриптах/тестах).

## Раскрытие переменных окружения

Все свойства опций, содержащие пути, должны раскрывать переменные окружения через `Environment.ExpandEnvironmentVariables` в сеттерах (C# 14 `field` keyword).

```csharp
public sealed class StorageOptions
{
    public required string DataPath
    {
        get => field;
        set => field = Environment.ExpandEnvironmentVariables(value);
    }

    public required int WaitSettingsUpdateSeconds
    {
        get => field;
        set => field = value;
    }
}
```

## Правила

- В `appsettings.json` пути пишутся через переменные: `%ZAGGY_CONFIG%/state-settings.json`, `%ZAGGY_TEMP%/zaggy/...`.
- `Bootstrapper.SetEnvironmentVariables()` создаёт недостающие директории перед биндингом опций и выставляет переменные окружения.
- Всегда используй `Path.Join` для склеивания сегментов пути, а не `Path.Combine`.
- Секция конфигурации в `appsettings.json` обязана называться как класс опций.
- Файл `HostApplicationBuilderExtensions.cs` помечен `#:NO_AI` — не меняй его логику.

## Переменные окружения

| Переменная | Назначение |
|------------|-----------|
| `ZAGGY_APP` | Папка с приложением (в ней темы и ассеты) |
| `ZAGGY_TEMP` | Временные файлы |
| `ZAGGY_CONFIG` | Пользовательские конфиги и файлы настроек |
| `ZAGGY_DATA` | Пользовательские данные (например, внешние темы) |
| `ZAGGY_STATE` | Логи и состояние |
| `ZAGGY_CACHE` | Кэш |

## Регистрация в DI

`Configure<T>` создаёт и регистрирует `IOptions<T>`/`IOptionsSnapshot<T>`/`IOptionsMonitor<T>` штатным механизмом Microsoft.Extensions.Options. В `Bootstrapper.cs` для каждого класса опций вызывается `.AddOptions<T>()` (см. выше). Отдельная регистрация `IOptions<>` вручную не нужна.

## Где лежат опции

- `src/desktop/ZaggyCode.Avalonia/Options/` — UI-опции (`FontSizeOptions`, `PopupOptions`, `AboutOptions`, `LoadingOptions`, `MapAnimationOptions`, `CodeThemeDisplayNameOptions`, `CodeThemeIconOptions`).
- `src/desktop/ZaggyCode.Core/RobotGameCore/Options/` — опции ядра (`MapOptions`).
- `src/desktop/ZaggyCode.Modules/*/Options/` — опции модулей (`StorageOptions`, `ThemeOptions`, `TempOptions`, `MetadataOptions`, `LoggingCompressOptions`, `PythonScriptsOptions`, `PythonValidationOptions`, `SpeedMillisecondsOptions`, `BackgroundTaskNameOptions`, `ThemeColorDisplayNameOptions`, `PythonDefaultSettingsOptions`, `CSharpDefaultSettingsOptions`).
