# Обновление тем

Всё, что нужно делать при изменении цветов, добавлении нового цвета темы, правке `Theme`, `Colors.axaml`, генератора тем и `.zct`-архивов.

## Пайплайн цвета

Цвет темы проходит цепочку:

`Theme` (Core) → `theme.xml` (внутри `.zct`) → `ThemeApplier` (рефлексия по строковым свойствам `Theme`) → `IThemeSetterProxy.SetColor` → ресурсы `{имя}Color` + `{имя}Brush`.

`ThemeApplier` отражает `typeof(Theme).GetProperties()`, где тип свойства — `string`, и вызывает `SetColor(resourceName, hex)`. `resourceName` — имя свойства, у которого отрезан суффикс `Color`, если он есть.

Следствие для нейминга:

- свойство `MapWallColor` даёт ресурсы `MapWallColor` / `MapWallBrush`;
- свойство без суффикса `Color` (например `GoalColor1`) даёт ресурсы `GoalColor1Color` / `GoalColor1Brush`.

## Добавление нового цвета темы

1. **Модель** `src/desktop/ZaggyCode.Core/Theming/Model/Theme.cs` — объяви `required` строковое свойство и `[XmlElement("...")]`.
2. **Генератор** `dev/scripts/generate-themes.cs` — добавь параметр в `CreateTheme`, передай его в инициализатор `Theme`, затем задай значение для каждой из 4 тем (`Primus`, `Tero`, `Viola`, `Brilla`). Значение `Primus` обязано совпадать с `Colors.axaml`.
3. **Default-ресурсы** `src/desktop/ZaggyCode.Avalonia/Views/Styles/Colors/Colors.axaml` — добавь пару ресурсов по конвенции:
   ```xml
   <Color x:Key="FooColor">#RRGGBB</Color>
   <SolidColorBrush Color="{DynamicResource FooColor}" x:Key="FooBrush" />
   ```
   Это **клон темы Primus** (дефолтные значения до применения темы). Перед правкой сверь значения ключей в `Colors.axaml` с аргументами темы `Primus` в `generate-themes.cs`; расхождения исправь.
4. **Пересоздай архивы `.zct`**:
   ```bash
   rm -f dev/themes/*.zct
   dotnet run dev/scripts/generate-themes.cs
   rm -f src/desktop/ZaggyCode.Avalonia/Themes/*.zct
   cp dev/themes/*.zct src/desktop/ZaggyCode.Avalonia/Themes/
   ```
5. **Тесты** — обнови тесты, где создаётся `Theme` (`ThemeCreatorTests.CreateTheme`).
6. **Проверка** — `dotnet build` и профильные тесты (`ThemeCreatorTests`, `ThemeCopierTests`).

## Правила

- **Никогда не хардкодь цвета** в контролах и XAML — только `DynamicResource` и ресурсы темы.
- `ThemeApplier` и `ThemeSetterProxy` менять не нужно: они сами разложат новое свойство `Theme` в ресурсы.
- Перед правкой `Colors.axaml` убедись, что он соответствует Primus.
- Файлы с `#:NO_AI` — только в рамках разрешений из скилла `ai-permissions`.

## Структура архива темы

- `theme.xml` — сериализованный `Theme` (`XmlSerializer<Theme>`, корневой элемент `<theme>`).
- `meta.json` — `ThemeMetadata` для карточки темы в настройках (поля — превью-цвета).

Проверка содержимого: `tar -tjf src/desktop/ZaggyCode.Avalonia/Themes/Primus.zct` → внутри `meta.json` + `theme.xml`.

## Хранение и доступность

- `SystemThemesFolder` (`%ZAGGY_APP%/Themes`) — системные темы из сборки, `IsSystemTheme == true`.
- `ExternThemesFolder` (`%ZAGGY_DATA%/themes`) — пользовательские (скопированные), `IsSystemTheme == false`. Их можно удалять и редактировать.
- `ThemeCatalog` — перечисление и загрузка; `ThemeCopier` — копирование; `ThemeDeleter` — удаление (запрещает системные темы).
- `ThemeEditorService` — редактирование цветов темы.

## Регистрация в DI и применение

- Сервисы `ThemeCatalog` / `ThemeCopier` / `ThemeDeleter` (Modules) попадают в DI автоматически через `Scrutor`-скан в `Bootstrapper.cs` как **Singleton** (`AsImplementedInterfaces`).
- Интерфейсы расположены в `ZaggyCode.Core.Theming.Interfaces`; `IThemeDeleter` подключается в `AppearanceSettingsViewModel` через цепочку `MainWindowViewModel → SettingsViewModel → AppearanceSettingsViewModel`.
- `ThemeApplier.ApplySavedThemeAsync()` применяет `CurrentTheme` из `ThemeSettings`.
- `ThemeApplier.ApplyThemeAsync(name)` загружает `.zct`, читает `Theme` и проставляет цветовые ресурсы. Если темы нет — фолбэк на `Primus` (`FallbackThemeName`), `CurrentTheme` сбрасывается на `Primus`, показывается `ThemeNotFoundWindow`.
