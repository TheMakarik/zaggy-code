# Архитектура проекта

Как устроен ZaggyCode: проекты, зависимости, интерфейсы, DI и ключевые решения.

## Что это за проект

**ZaggyCode** — desktop-приложение, аналог **КуМира**, для обучения основам программирования. Пользователь пишет код на выбранном языке (C#, Python и расширяемом наборе раннеров), запускает его и видит результат на игровом поле с исполнителем-роботом.

## Проекты и зависимости

| Проект | Ответственность | Зависит от |
|--------|-----------------|------------|
| `ZaggyCode.Core` | Абстракции: интерфейсы, модели, enum, DTO, события, атрибуты, опции ядра (`RobotGameCore/Options`). Не зависит ни от чего, кроме базовых пакетов. | — |
| `ZaggyCode.Modules` | Реализации модулей: `Data`, `Theming`, `Archiving`, `BackgroundManagement`, `RobotGameCore`, `LanguageRuntime`, `GamesCore`, `HostedServices`. | `Core` |
| `ZaggyCode.Avalonia` | UI на Avalonia + композиция приложения, `Bootstrapper`, ViewModels, Views, прокси, `appsettings.json`. | `Modules` (транзитивно `Core`) |
| `ZaggyCode.Tests` | Юнит-тесты модулей. | `Core`, `Modules` |

Правило направленности: `Core` не знает о `Modules` и тем более об `Avalonia`. Реализации кладутся в `Modules`, UI и склейка — в `Avalonia`.

## Как хранятся интерфейсы

- Интерфейсы лежат в `ZaggyCode.Core` в папке `Interfaces` соответствующего модуля/домена:
  - `Core/Archiving/Interfaces` — `IArchiveCompressor`, `IArchiveReader`, `IMetadataCache`, `IMetadataParser`
  - `Core/Data/Interfaces` — `IStorage`, `ISettingsStorage<T>`, `ISettingStorageFacade`, `IStorageFacade`, `IGameCodeStorage`, `ITempFolderProvider`, `ISpecialFolderProvider`
  - `Core/Theming/Interfaces` — `IThemeCatalog`, `IThemeCopier`, `IThemeCreator`, `IThemeDeleter`, `IThemeEditorService`, `IThemeSearchService`, `IThemeSetterProxy`, `IThemeDialogProxy`
  - `Core/LanguageRuntime/Interfaces` — `ILanguageRunner`
  - `Core/RobotGameCore/Interfaces` — `IRobotController`, `IRobotExecutor`, `IRobotGameEngine`
  - `Core/Proxies/Interfaces` — `IRobotGameEditorProxy`, `IRobotGameMapProxy`, `IRobotGameTerminalProxy`
- Реализации — в `ZaggyCode.Modules` в одноимённых папках; исключения для UI-специфичных прокси — в `Avalonia/Proxies`.
- Интерфейсы — контракт между слоями; UI и модули зависят от интерфейсов из `Core`, а не от конкретных реализаций.
- В интерфейсах члены объявляются подряд, без пустых строк между ними.

## DI и композиция

Регистрация зависимостей — в `ZaggyCode.Avalonia/Bootstrapper.cs`. Используется **Scrutor** для сканирования сборок (`Core`, `Modules`, `Avalonia`):

- `ViewModel`-ы (`AssignableTo<ViewModelBase>`) → `Singleton`, `AsSelf`. Исключение: `SettingsViewModel` регистрируется `Transient`, чтобы перечитывать настройки при каждом открытии.
- Типы, реализующие `IDisposable`/`IAsyncDisposable` (кроме `ILanguageRunner`) → `Scoped`, `AsImplementedInterfaces`.
- Типы с `LanguageAttribute` → `Singleton`, `AsImplementedInterfaces`, keyed по языку (`WithServiceKey`).
- Остальные сервисы → `Singleton`, `AsImplementedInterfaces`.
- Прокси и часть сервисов регистрируются вручную (`AddSingleton<IArchiveCompressor, TarBZip2ArchiveCompressor>`, прокси и т.п.).
- Настройки — через `AddOptions<T>` (`Extensions/HostApplicationBuilderExtensions.cs`): биндит секцию `appsettings.json` с именем, совпадающим с именем типа `T`; список опций перечислен в `Bootstrapper`.
- Хранилища настроек регистрируются extension-методами в `Extensions/ServiceCollectionExtensions.cs` (`AddStateSettingsStorage`, `AddViewSettingsStorage`, `AddThemeSettingsStorage`, `AddPythonSettingsStorage`, `AddCSharpSettingsStorage`).

Подробности по опциям — скилл `csharp-ioptions`; по настройкам — `settings`.

## Ключевые подсистемы

### Хранение и настройки

- Модели настроек в `Core/Data/Model`: `StateSettings`, `ViewSettings`, `ThemeSettings`, `PythonSettings`, `CSharpSettings`; реализуют `INotifyPropertyChanged`.
- `SettingsStorage<T>` (`Modules/Data`) держит живое значение в памяти (`Value`), сохраняет в JSON атомарно, умеет `Revert`, `ToDefaultAsync`, `FlashAtBackground`.
- `SettingStorageFacade` выполняет операции сразу над всеми настройками и репортит прогресс через `IBackgroundTaskHelper`.
- Значения по умолчанию — секции `Default*Settings` в `appsettings.json`.

### Темы

- `Theme` (`Core/Theming/Model`) → `.zct`-архив (`theme.xml` + `meta.json`) → `ThemeApplier` (рефлексия по строковым свойствам) → `IThemeSetterProxy.SetColor` → ресурсы `{имя}Color`/`{имя}Brush`.
- Системные темы — в `%ZAGGY_APP%/Themes`, пользовательские — в `%ZAGGY_DATA%/themes`.
- Подробности — скилл `on_theme_updates`.

### Игры и языки

- `RobotGameCore` — движок игры, исполнитель/робот, карта, валидаторы (`Core/RobotGameCore`, `Modules/RobotGameCore`).
- `LanguageRuntime` — раннеры языков (`ILanguageRunner`, `LanguageAttribute`), `LanguageRunnerFactory`, C# на Roslyn, Python на IronPython; валидация имён функций Python.
- `GamesCore` — общие enum-ы/метаданные игр.
- `Archiving` — архивы SharpCompress (`.zct`, компрессия), метаданные.
- `BackgroundManagement` — фоновые задачи с прогрессом и именами (`BackgroundTaskKind`, `IBackgroundTaskHelper`).

### UI и коммуникация

- MVVM на ReactiveUI + Avalonia; ViewModel не знает о View/контролах.
- `Interaction<TInput, TOutput>` — View → ViewModel; `MessageBus` — ViewModel → ViewModel.
- Прокси (`RobotGameEditorProxy`, `RobotGameMapProxy`, `RobotGameTerminalProxy`, `ThemeSetterProxy`, `ThemeDialogProxy`) связывают ViewModel/сервисы с контролами и UI.
- Правила UI — скилл `avalonia-styling`.

## Общие инфраструктурные решения

- `Directory.Build.props`: `LangVersion=15`, `TreatWarningsAsErrors=true`, `Nullable=enable`, `ImplicitUsings=enable`, целевой `net11.0`.
- Глобальные `using` — в `GlobalUsings.cs` каждого проекта.
- Логирование — Serilog (`Log.Logger`), конфигурация из `appsettings.json`.
- Переменные окружения путей: `ZAGGY_APP`, `ZAGGY_TEMP`, `ZAGGY_CONFIG`, `ZAGGY_DATA`, `ZAGGY_STATE`, `ZAGGY_CACHE` (создаются в `Bootstrapper.SetEnvironmentVariables`).
- Файлы с `#:NO_AI` / `#:WARN_AI` — см. скилл `ai-permissions`.
- Скиллы лежат в `skills/<имя>/SKILL.md`; применяй их по таблице из `AGENTS.md`.
