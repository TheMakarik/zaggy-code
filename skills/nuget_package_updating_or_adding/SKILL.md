# Обновление и добавление NuGet-пакетов

Что делать при обновлении версий NuGet-пакетов и при добавлении нового пакета в проект.

## Что обновлять

Версии зависимостей — в `PackageReference` внутри `*.csproj`:

- `src/desktop/ZaggyCode.Avalonia/ZaggyCode.Avalonia.csproj`
- `src/desktop/ZaggyCode.Modules/ZaggyCode.Modules.csproj`
- `src/desktop/ZaggyCode.Core/ZaggyCode.Core.csproj`
- `tests/ZaggyCode.Tests/ZaggyCode.Tests.csproj`

## Обязательное правило

**После любого обновления или добавления пакета обнови его версию/компонент в списке компонентов окна «О приложении».**

Версии компонентов хранятся не в ассембли и не в коде, а в `appsettings.json` (секция `AboutOptions`, которая получается через `IOptions<AboutOptions>`):

```
src/desktop/ZaggyCode.Avalonia/appsettings.json → "AboutOptions" → "Components"
```

У каждого компонента есть поля:

| Поле | Назначение |
|------|-----------|
| `Name` | Отображаемое название |
| `Version` | Версия, совпадающая с `PackageReference` |
| `Description` | Краткое описание компонента |
| `WebsiteUrl` | Необязательный сайт |
| `GitHubUrl` | Необязательный репозиторий |
| `IconFileName` | Имя файла иконки в папке `ComponentsIconsFolder` |

Иконки лежат в `src/desktop/ZaggyCode.Avalonia/Assets/ComponentsIcons`. Если у пакета появилось или сменилось лого — положи его туда и обнови `IconFileName`. Для пакетов Microsoft используй `dotnet.svg`, для пакетов без собственного лого — `nuget.svg`.

## Обновление версии пакета

1. Обнови `PackageReference` в нужном `.csproj`.
2. Найди этот пакет в секции `AboutOptions.Components` в `appsettings.json` и обнови `Version`.
3. Если пакет входит в семейство, которое уже есть в списке (см. правило семейств ниже), не создавай отдельную строку — обнови существующую.
4. Выполни `dotnet build ZaggyCode.slnx`.
5. Проверь окно «О приложении» → вкладка «Компоненты»: название, версия и кнопки должны отображаться.

## Добавление нового пакета

1. Добавь `PackageReference` в нужный `.csproj` (только в тот проект, который реально использует пакет; в `Tests` — если он нужен тестам).
2. **Обнови `IOptions<T>`**, если пакету нужны настройки:
   - добавь/обнови класс опций (`required`-свойства; для путей — раскрытие `Environment.ExpandEnvironmentVariables` в сеттере);
   - добавь секцию с тем же именем, что имя класса опций, в `src/desktop/ZaggyCode.Avalonia/appsettings.json`;
   - зарегистрируй опции через `.AddOptions<T>()` в `Bootstrapper.cs` (при необходимости — также регистрацию сервисов пакета в DI);
   - используй настройки через `IOptions<T>`. Подробности — скилл `csharp-ioptions`.
3. Добавь компонент в `AboutOptions.Components` в `appsettings.json` (с актуальной версией, описанием, ссылками и `IconFileName`) и положи файл иконки в `Assets/ComponentsIcons`. Ставь компонент в списке по важности, а не по алфавиту.
4. Выполни `dotnet build ZaggyCode.slnx`.
5. Проверь окно «О приложении» → вкладка «Компоненты»: новый компонент с названием, версией и кнопками должен отображаться.

## Если иконки нет

`AboutViewModel` проверяет существование файла иконки через `File.Exists`:

- при отсутствии файла компонент логируется как ошибка и **пропускается** (окно не падает);
- поэтому для нового компонента обязательно добавь файл иконки, иначе он не появится в списке.

## Текущие компоненты

Порядок в `appsettings.json` — это порядок отображения (по важности), а не алфавитный.

| Компонент | Пакет | Иконка |
|-----------|-------|--------|
| .NET | платформа | `dotnet.svg` |
| AvaloniaUI | `Avalonia` | `avalonia.png` |
| ReactiveUI | `ReactiveUI.Avalonia` | `reactiveui.png` |
| System.Reactive | `System.Reactive` | `systemreactive.png` |
| DynamicData | `DynamicData` | `dynamicdata.png` |
| ObservableCollections | `ObservableCollections` | `observablecollections.png` |
| IronPython | `IronPython` | `ironpython.png` |
| DynamicLanguageRuntime | `DynamicLanguageRuntime` | `nuget.svg` |
| Microsoft.Extensions.Hosting | `Microsoft.Extensions.Hosting` | `dotnet.svg` |
| Serilog | `Serilog` | `serilog.png` |
| Microsoft.CodeAnalysis.Scripting | `Microsoft.CodeAnalysis.Scripting` | `dotnet.svg` |
| Scrutor | `Scrutor` | `nuget.svg` |
| SharpCompress | `SharpCompress` | `nuget.svg` |
| AvalonEdit | `Avalonia.AvaloniaEdit` | `avaloniaedit.png` |
| AvaloniaEdit.TextMate | `AvaloniaEdit.TextMate` | `avaloniaedittextmate.png` |
| Svg.Controls.Skia.Avalonia | `Svg.Controls.Skia.Avalonia` | `nuget.svg` |
| Markdown.Avalonia | `Markdown.Avalonia` | `nuget.svg` |
| Xaml.Behaviors.Interactivity | `Xaml.Behaviors.Interactivity` | `xamlbehaviors.png` |
| VirtualTerminal | `VirtualTerminal.Avalonia` | `nuget.svg` |
| Material.Icons.Avalonia | `Material.Icons.Avalonia` | `materialdesignicons.svg` |

Пакеты одного семейства не дублируются отдельными строками: `Avalonia.*` покрывает `AvaloniaUI`, `Microsoft.Extensions.*` — `Microsoft.Extensions.Hosting`, `Serilog.*` — `Serilog`. Сборочные генераторы и dev-инструменты (`ReactiveUI.SourceGenerators`, `AvaloniaUI.DiagnosticsSupport`) в список компонентов не входят.
