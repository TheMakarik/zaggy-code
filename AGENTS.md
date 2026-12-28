# AGENTS.md

Правила и контекст для ИИ-агентов, работающих с проектом **ZaggyCode**.

## Что это за проект

**ZaggyCode** — desktop-приложение (аналог **КуМира**) для обучения основам программирования. Пользователь пишет код на выбранном языке (C#, Python и расширяемый набор раннеров), запускает его и видит результат на игровом поле с исполнителем-роботом. Интерфейс на русском языке.

Лицензия — GNU GPL v3 (`LICENSE`). Кодекс поведения — `CODE_OF_CONDUCT.md`.

## Стек

- **Платформа:** .NET 11 (`net11.0`), `LangVersion=15`, `Nullable=enable`, `TreatWarningsAsErrors=true`.
- **UI:** Avalonia 12, ReactiveUI, DynamicData, Material.Icons.Avalonia, AvaloniaEdit + TextMate, Markdown.Avalonia, Svg.Controls.Skia.Avalonia, Xaml.Behaviors.Interactivity, VirtualTerminal.Avalonia.
- **Backend/инфраструктура:** Microsoft.Extensions.Hosting/DI/Options/Logging, Serilog, Scrutor.
- **Языки:** Roslyn (`Microsoft.CodeAnalysis.CSharp.Scripting`), IronPython + DynamicLanguageRuntime.
- **Архивы/данные:** SharpCompress, System.Text.Json (source-generated контексты), XML-сериализация тем.
- **Тесты:** сейчас в проекте xUnit, FakeItEasy, FluentAssertions, AutoFixture. Целевой стек для новых тестов — **TUnit**, **TUnit.Mocks**, **Bogus** (см. скилл `writing-tests`; миграция существующих тестов — отдельная задача).

## Архитектура и решения

Четыре проекта:

| Проект | Ответственность |
|--------|-----------------|
| `src/desktop/ZaggyCode.Core` | Абстракции: интерфейсы, модели, enum, DTO, события, атрибуты, опции ядра. Не зависит от других проектов. |
| `src/desktop/ZaggyCode.Modules` | Реализации модулей: `Data`, `Theming`, `Archiving`, `BackgroundManagement`, `RobotGameCore`, `LanguageRuntime`, `GamesCore`, `HostedServices`. Зависит только от `Core`. |
| `src/desktop/ZaggyCode.Avalonia` | Avalonia UI, ViewModels, Views, прокси, композиция приложения: `Bootstrapper`, `appsettings.json`. Зависит от `Modules` (и транзитивно от `Core`). |
| `tests/ZaggyCode.Tests` | Юнит-тесты модулей (`Core`/`Modules`). |

Ключевые решения:

- **Интерфейсы — в `Core`**, реализации — в `Modules`; UI работает через абстракции. Подробности — скилл `code-architecture`.
- **DI через Scrutor** в `Bootstrapper.cs`: ViewModels → Singleton (кроме `SettingsViewModel` → Transient), `IDisposable`/`IAsyncDisposable` → Scoped, типы с `LanguageAttribute` → Singleton keyed по языку, остальные сервисы → Singleton.
- **Настройки:** `IOptions<T>` через собственный `AddOptions<T>` (секция `appsettings.json` = имя типа), живые модели в `SettingsStorage<T>` (`Value` с `INotifyPropertyChanged`, отложенное сохранение, revert/сброс), синхронизация окон через `MessageBus`. Любая настройка из окна настроек обязана быть и в верхнем меню (`full-menu` и `compact-menu`). Подробности — скиллы `csharp-ioptions` и `settings`.
- **Темы:** `Theme` (Core) → `.zct` (`theme.xml` + `meta.json`) → `ThemeApplier` (рефлексия по строковым свойствам) → `IThemeSetterProxy.SetColor` → ресурсы `{имя}Color`/`{имя}Brush`; цвета не хардкодятся. Подробности — скилл `on_theme_updates`.
- **UI:** MVVM на ReactiveUI; ViewModel не знает о View и `Material.Icons`; View ↔ ViewModel через `Interaction`, ViewModel ↔ ViewModel через `MessageBus`; code-behind минимальный, визуальные поведения — в `Views/Behaviors`; конвертеры — `MarkupExtension`. **`Controls` — без `.axaml`, `UserControls` — с `.axaml`.** Подробности — скилл `avalonia-styling`.
- **Аннотации файлов:** без аннотации — можно всё; `#:NO_AI` — только рефакторинг без изменения логики/перенос/тесты/изучение/поиск бага; `#:WARN_AI` — критически важный файл, при изменении обязательно уведомить, покрыть тестами и попросить пользователя проверить. Подробности — скилл `ai-permissions`.
- **Окружение:** переменные путей `ZAGGY_APP`, `ZAGGY_TEMP`, `ZAGGY_CONFIG`, `ZAGGY_DATA`, `ZAGGY_STATE`, `ZAGGY_CACHE`, создаются в `Bootstrapper.SetEnvironmentVariables()`.

## Скиллы: где и как применять

Все скиллы лежат в `skills/<имя>/SKILL.md`. Перед задачей открой и применяй все скиллы, подходящие по таблице; при пересечении правил учитывай более специализированный скилл. Скиллы — источник подробных правил; этот файл даёт только обзор.

| Скилл | Когда применять |
|-------|-----------------|
| `ask-questions` | Нужно решить: спрашивать пользователя или делать самому; творческие задачи и вопросы про библиотеки/неоднозначности |
| `context7-usings` | Работа с библиотеками/API/версиями/миграциями: когда обязательно смотреть актуальную документацию через Context7 |
| `code-architecture` | Понимание устройства проекта, слоёв, интерфейсов, DI и подсистем |
| `code-styling` | Написание/правка любого C#-кода (кроме Avalonia UI): `var`, условия, коллекции, async, именование, структура файлов |
| `avalonia-styling` | Написание/правка XAML и Avalonia UI: Controls/UserControls, стили, behaviors, конвертеры, code-behind, ViewModel/View |
| `writing-tests` | Придумывание, структура, запуск тестов; CoreLogic/CornerLogic; TUnit/TUnit.Mocks/Bogus |
| `ai-permissions` | Работа с файлами, у которых есть/нужна аннотация `#:NO_AI` или `#:WARN_AI` |
| `settings` | Добавление/изменение настроек приложения и их отображения |
| `csharp-ioptions` | Добавление/изменение `IOptions<T>` и конфигурации путей |
| `on_theme_updates` | Изменение тем и цветов, `Theme`, `Colors.axaml`, `.zct` |
| `nuget_package_updating_or_adding` | Обновление и добавление NuGet-пакетов, компонентов «О приложении» и связанных `IOptions<T>` |

При добавлении, изменении или удалении скилла обнови таблицу здесь в том же изменении.

## Процесс работы

1. Перед изменениями ознакомься с кодом вокруг места правки и примени нужные скиллы.
2. Проверь аннотацию файла (`#:NO_AI`, `#:WARN_AI`) — см. `ai-permissions`.
3. После изменений проверяй сборку: `dotnet build` (для всего решения — `dotnet build ZaggyCode.slnx`).
4. **Тесты запускай только если изменения могли потенциально изменить их результат** (затронут тестируемую логику или сами тесты). Правки только в UI/XAML/документации/скиллах тестов не требуют. Команда: `dotnet test tests/ZaggyCode.Tests`. Подробности — скилл `writing-tests`.
5. Не оставляй закомментированный код, временные решения и плейсхолдеры.
6. Не трогай и не коммить чужие/незавершённые изменения, если задача этого не требует.

## Git и ветки

- По умолчанию изменения коммитятся и пушутся прямо в `master`.
- Отдельная ветка и пулл-реквест создаются только по явному указанию пользователя.
- Пулл-реквесты: только когда пользователь прямо попросил сделать PR; по умолчанию PR не создаётся.

## Коммиты

Формат заголовка:

```text
<Краткое описание изменений> (<Пометка>)
```

- Кратко, что именно изменилось; прошедшее время: «Добавил», «Убрал», «Разделил», «Исправил».
- Без точки в конце.
- Один коммит — одно логическое изменение.
- В конце заголовка обязательна пометка:
  - `(Написан руками)` — код написан человеком;
  - `(Добавлен с помощью <ИИ>)` — с указанием конкретной модели;
  - `(Добавлен с помощью <ИИ 1>, <ИИ 2>)` — если использовалось несколько ИИ.
- Подробности, если нужны, — в теле коммита; пометка остаётся в конце заголовка.

Примеры:

```text
Добавил IRobotController и упростил IRobotExecutor (Добавлен с помощью DeepSeek V4.1 Flash)
Разделил настройки на StateSettings и ViewSettings (Написан руками)
Переписал рендер карты и добавил анимации (Добавлен с помощью DeepSeek V4.1 Flash, Claude Opus 4.1)
```

Плохо: `fix`, `изменения`, `Добавил IRobotController` (без пометки).
