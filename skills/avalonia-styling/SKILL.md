# Стиль Avalonia UI

Правила написания Avalonia UI кода и XAML в `ZaggyCode.Avalonia`.

## Controls vs UserControls — главное правило

Разница между `Controls` и `UserControls` определяется наличием `.axaml`-файла:

- **`Controls`** — контролы **БЕЗ `.axaml`-файлов**. Наследуются от `Control` / `TemplatedControl` или другого контрола, строят внешний вид кодом (или только поведение/логика), не имеют пары `.axaml` + `.axaml.cs`.
- **`UserControls`** — контролы **С `.axaml`-файлами**. Наследуются от `UserControl`, имеют пару `Foo.axaml` + `Foo.axaml.cs`.

Отсюда управляется папка: если у контрола есть `.axaml` — он обязан лежать в `Views/UserControls`; если `.axaml` нет — в `Views/Controls`. Не клади XAML-контрол в `Controls` и код-only контрол в `UserControls`.

## Структура UI-папок в ZaggyCode.Avalonia

```
Views/
├── Behaviors/          # Поведения для взаимодействия (TextEditorZoomBehavior, TerminalZoomBehavior)
├── Converters/         # Конвертеры как MarkupExtension (Common, Map, Themes)
├── Controls/           # Контролы БЕЗ .axaml (DialogTitleBar, LoadingDotsControl, ThemeSchemePreview)
├── UserControls/       # Контролы С .axaml (MapControl, GameControl, PointControl, SettingsView...)
├── Styles/             # Стили: папка на контрол, файл на класс стиля
│   ├── Colors/         # Цветовые ресурсы (Colors.axaml)
│   ├── Common/         # База: окно, фоны, панели, карточки, подсказки
│   ├── Button/         # icon-button, run-button, primary-action и т.д.
│   ├── ComboBox/       # ComboBox, ComboBoxItem, language-selector
│   ├── Menu/           # MenuThemes, пункты меню, full/compact
│   ├── Editor/         # TextEditor, GridSplitter
│   ├── Flyout/         # презентеры попапов
│   ├── Settings/       # стили окна настроек
│   └── MainStyles.axaml  # StyleInclude всех файлов
├── Dialogs/            # Диалоговые окна
├── Records/            # UI-записи
├── Utils/              # UI-утилиты
├── TerminalEngine/     # Реализация xterm движка (VirtualTerminal.Avalonia)
└── TextEditing/        # Подсветка/редактирование текста
```

## Форматирование по XAML Styler

- Каждый атрибут — на новой строке.
- Порядок атрибутов: `x:Class`, `xmlns`, `x:DataType`, остальные атрибуты.

```xml
<rxui:ReactiveWindow
    x:Class="ZaggyCode.Avalonia.Views.MainWindow"
    x:DataType="vm:MainWindowViewModel"
    xmlns="https://github.com/avaloniaui"
    xmlns:rxui="http://reactiveui.net"
    xmlns:vm="using:ZaggyCode.Avalonia.ViewModels"
    xmlns:converters="clr-namespace:ZaggyCode.Avalonia.Views.Converters"
    Background="{DynamicResource BackgroundBrush}"
    Foreground="{DynamicResource ForegroundBrush}"
    Title="Программирование с Загги">
```

- `Grid` с определениями — одной строкой:

```xml
<Grid ColumnDefinitions="Auto,*,Auto" RowDefinitions="Auto,Auto,*">
```

- Элементы внутри `Grid` — атрибуты на отдельных строках:

```xml
<StackPanel
    Grid.Column="0"
    Grid.Row="0"
    Orientation="Horizontal"
    Spacing="12">
```

## Стили

Выноси повторяющуюся логику в стили:

```xml
<Style Selector="Button.icon-button">
    <Setter Property="Width" Value="32" />
    <Setter Property="Height" Value="32" />
    <Setter Property="Padding" Value="0" />
    <Setter Property="Background" Value="Transparent" />
</Style>

<Style Selector="Button.icon-button.window-control">
    <Setter Property="Width" Value="36" />
    <Setter Property="Height" Value="36" />
</Style>
```

Использование:

```xml
<Button Classes="icon-button run-button" Command="{Binding ExecuteCodeCommand}">
    <materialIcons:MaterialIcon Kind="Play" />
</Button>
```

## Colors и темы

- **Никогда не хардкодь цвета** в контролах и XAML — только `DynamicResource` и ресурсы темы.
- Добавление/изменение цветов и тем — см. скилл `on_theme_updates`.

## Адаптивность через конвертеры

```xml
<Menu IsVisible="{Binding Bounds.Width, Converter={converters:WidthToVisibilityConverter}, ConverterParameter='>=900'}">
    <!-- Полное меню -->
</Menu>

<Menu IsVisible="{Binding Bounds.Width, Converter={converters:WidthToVisibilityConverter}, ConverterParameter='<900'}">
    <!-- Компактное меню -->
</Menu>
```

## Конвертеры

- Конвертер реализуй как **`MarkupExtension` + `IValueConverter`**, чтобы использовать его в XAML без создания экземпляров в ресурсах.
- Если `ConvertBack` не поддерживается — всегда выбрасывай `NotSupportedException`.
- Название должно отражать действие: `BooleanToVisibilityConverter`, `EnumToStringConverter`.
- Суффикс `Converter` обязателен.
- Размещай в `Views/Converters/` (подпапки `Common`, `Map`, `Themes`).
- В XAML всегда используй конвертер как `MarkupExtension` без `StaticResource`.

```csharp
public sealed class BooleanToVisibilityConverter : MarkupExtension, IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not bool boolValue)
            return AvaloniaProperty.UnsetValue;

        return boolValue ? Visibility.Visible : Visibility.Collapsed;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();

    public override object ProvideValue(IServiceProvider serviceProvider) => this;
}
```

```xml
<!-- Хорошо -->
<TextBlock IsVisible="{Binding ShowSidebar, Converter={converters:InverseBooleanConverter}}" />

<!-- Плохо — через ресурсы -->
<TextBlock IsVisible="{Binding ShowSidebar, Converter={StaticResource InverseBooleanConverter}}" />
```

Пример с enum:

```csharp
public sealed class PythonValidationResultToStringConverter : MarkupExtension, IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not PythonFunctionNameValidationResult result)
            return null;

        return result switch
        {
            PythonFunctionNameValidationResult.Success => string.Empty,
            PythonFunctionNameValidationResult.Empty => "Имя функции не может быть пустым",
            _ => "Некорректное имя функции"
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();

    public override object ProvideValue(IServiceProvider serviceProvider) => this;
}
```

`IMultiValueConverter` для `MultiBinding`:

```csharp
public sealed class IsNotEqualConverter : MarkupExtension, IMultiValueConverter
{
    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values.Count != 2)
            return false;

        return !Equals(values[0], values[1]);
    }

    public override object ProvideValue(IServiceProvider serviceProvider) => this;
}
```

Неправильно — конвертер без `MarkupExtension`, который регистрируется в ресурсах и требует создания экземпляра.

## Code-behind и поведения

### Правило

В code-behind (`*.axaml.cs`) допустим только **минимальный** код:

- `InitializeComponent()`;
- доступ к именованным контролам, которые не вынести в поведение (например, чтобы передать контрол в прокси или сервис);
- регистрация `Interaction`-обработчиков, которым нужен `Window` / `TopLevel`.

Всё остальное **выноси в Behavior** (`Interaction.Behaviors`), если это можно сделать без усложнения.

### Что обязательно выносить

- Перетаскивание окна за шапку.
- Ресайз окна за края/углы.
- Изменение размера/позиции контролов по жестам (zoom, раскрытие панелей).
- Реакции на `PointerEntered`/`PointerExited`, если они не завязаны на бизнес-логику.
- Синхронизацию состояний контрола с VM-свойством (двусторонние биндинги/поведения).
- Открытие/закрытие поповеров по событию контрола.

### Что можно оставить в code-behind

- Обработчики `Interaction`, возвращающие контролу данные (потоки терминала, выделенный текст).
- Показ окон (`ShowDialog`) — там нужен `Window`.
- Код, которому нужны и View-контрол, и сервисы одновременно (например, `Attach` прокси).
- Инициализация того, что нельзя выразить XAML (создание кастомных контролов в шапке).

### Как писать Behavior

- Класс в `Views/Behaviors`, наследуй `Behavior<Control>` или `Behavior<T>`.
- Параметры — через `StyledProperty` (можно биндить из XAML).
- Не обращайся к `DataContext` ради бизнес-логики: если нужно состояние — принимай его свойством.
- Подписки снимай в `OnDetaching`.
- Один Behavior — одна задача с говорящим именем: `WindowDragBehavior`, `WindowResizeBehavior`, `TextEditorZoomBehavior`.

```csharp
// Хорошо — XAML
<Border Interaction.Behaviors="{behaviors:WindowDragBehavior}" />

// Плохо — code-behind на каждое окно
HeaderBar.PointerPressed += (_, e) =>
{
    if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        BeginMoveDrag(e);
};
```

```xml
<avaloniaEdit:TextEditor>
    <Interaction.Behaviors>
        <behaviors:TextEditorZoomBehavior
            MaxFontSize="{Binding MaxFontSize}"
            MinFontSize="{Binding MinFontSize}"
            UpdateFontSizeCommand="{Binding UpdateFontSizeCommand}"
            ZoomStep="1" />
    </Interaction.Behaviors>
</avaloniaEdit:TextEditor>
```

### Чек-лист по code-behind

- [ ] В code-behind нет обработчиков чисто визуального поведения (drag/resize/hover/zoom).
- [ ] Обработчики `Interaction` не содержат бизнес-логики.
- [ ] Повторяющаяся логика окон вынесена в Behavior и переиспользуется.
- [ ] В Behavior нет обращений к `DataContext` вместо явных свойств.
- [ ] Подписки сняты при отсоединении.

## Разделение ViewModel и View

- **ViewModel не должна зависеть от View.** Не передавай в ViewModel типы `Control`, `Window`, `Panel`, `Visual` и другие UI-специфичные сущности Avalonia.
- Для коммуникации View → ViewModel используй `Interaction<TInput, TOutput>` из ReactiveUI.
- Для коммуникации ViewModel → ViewModel (например, изменение шрифта в одном месте должно отразиться в другом) используй `MessageBus` из ReactiveUI.
- ViewModel может оперировать абстракциями (`ICommand`, `Interaction`, сервисы), но не конкретными UI-контролами.
- **ViewModel не знает про иконки.** `Material.Icons` (`MaterialIconKind`, `MaterialIcon`) — это View-слой. В VM храни семантику (enum, имя иконки строкой из `IOptions`), а иконку выбирай в конвертере или контроле.

```csharp
// Плохо — VM знает про Material Icons
public MaterialIconKind DescriptionToggleIcon => IsDescriptionVisible
    ? MaterialIconKind.CodeTags
    : MaterialIconKind.BookOpenVariant;
```

```xml
<!-- Хорошо — VM отдаёт состояние, иконку выбирает View -->
<materialIcons:MaterialIcon
    Kind="{Binding IsDescriptionVisible, Converter={converters:DescriptionToggleIconConverter}}" />
```
