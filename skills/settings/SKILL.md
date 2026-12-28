# Настройки приложения

## Главное правило

**Любая новая настройка, добавленная в окно настроек, обязана также появиться в верхнем меню приложения.**

Пользователь должен иметь возможность изменить настройку, не открывая отдельное окно. Если настройка бинарная — добавь `MenuItem`-переключатель (`Theme="{StaticResource ZaggyToggleMenuItem}"`), если перечисление — подменю со `ItemsSource` через `EnumValuesConverter`, как у «Скорость» и «Положение боковой панели».

> Это правило — часть контракта окна настроек, а не пожелание. Проверяй оба меню в `MainWindow.axaml` (`full-menu` и `compact-menu`) — они дублируют друг друга.

## Архитектура настроек

```
StateSettings (Core) ──► ISettingsStorage<StateSettings> ──► MainWindowViewModel
ViewSettings (Core)  ──► ISettingsStorage<ViewSettings>  ──► MainWindowViewModel
     ▲                                                              │
     │                                                              ▼
SettingsViewModel ──► AppearanceSettingsViewModel            MessageBus
     │                                                              ▲
     └──────────────────── сохраняет + шлёт сообщение ──────────────┘
```

### Модели и файлы

- `src/desktop/ZaggyCode.Core/Data/Model/StateSettings.cs` — состояние пользователя: `LastLanguage`, `LastGamePath`, `LastSpeed`.
- `src/desktop/ZaggyCode.Core/Data/Model/ViewSettings.cs` — настройки отображения: `UseSystemTitleBar`, `DimParentWindows`, `CloseSettingsOnSave`, `SwapCodeAndMap`, `SidebarPosition`, `CodeFontSize`, `TerminalFontSize`, `CodeTheme`.
- `src/desktop/ZaggyCode.Core/Data/Model/ThemeSettings.cs`, `PythonSettings.cs`, `CSharpSettings.cs` — остальные страницы настроек.
- Все модели реализуют `INotifyPropertyChanged` через `SetField`.
- **Значения по умолчанию** — `appsettings.json` → `DefaultStateSettings.Settings`, `DefaultViewSettings.Settings`, `DefaultThemeSettings.Settings` и т.д. Поле обязано называться так же, как свойство соответствующей модели.
- **Файлы данных** — `state-settings.json`, `view-settings.json`, `theme-settings.json`, `python-settings.json`, `csharp-settings.json`; пути задаются в `StorageOptions` (секция `StorageOptions` в `appsettings.json`, через `%ZAGGY_CONFIG%`).
- **Регистрация хранилищ** — `Extensions/ServiceCollectionExtensions.cs`: `AddStateSettingsStorage`, `AddViewSettingsStorage`, `AddThemeSettingsStorage`, `AddPythonSettingsStorage`, `AddCSharpSettingsStorage`; вызываются в `Bootstrapper`.
- **Окно настроек** — `SettingsWindow` → `SettingsViewModel` → `GeneralSettingsViewModel` / `AppearanceSettingsViewModel` / `PythonSettingsViewModel` / `CSharpSettingsViewModel`; темы — `ThemesSettingsView`. Каждая страница сама решает, что показывать.
- **Синхронизация между окнами** — через `MessageBus`. При сохранении `SettingsViewModel.SaveSettingsAsync` сохраняет все хранилища (`_storageFacade.FlashAllAtBackground()`) и рассылает `SettingsSavedMessage`; `MainWindowViewModel` слушает сообщения.

### Хранилища настроек

`SettingsStorage<T>` (Modules) держит настройки в памяти, а файл пишет только по команде:

- `Value` — живой экземпляр модели (`INotifyPropertyChanged`), его правят все окна; изменения сразу видны везде.
- `HasChanges` — есть ли отличия от последнего сохранённого снимка.
- `FlushAsync()` — сериализует `Value` в JSON атомарно (временный файл + `File.Move`).
- `Revert()` — копирует значения из последнего сохранённого снимка обратно в живой `Value` (не заменяет экземпляр, чтобы не рвать биндинги).
- `ToDefaultAsync()` — копирует значения по умолчанию в `Value` и сразу сохраняет.
- `FlashAtBackground(waitBeforeFlash)` — запускает сохранение фоновой задачей через `IBackgroundTaskHelper`; при `waitBeforeFlash: true` ждёт паузы в изменениях (используется для размера шрифта).

`SettingStorageFacade` выполняет операции сразу над всеми файлами (`FlashAllAtBackground`, `RevertAllAtBackground`, `ToDefaultAllAtBackground`) и репортит прогресс в словарь `IBackgroundTaskHelper.BackgroundTasks` по одному `BackgroundTaskKind` на файл; общая операция идёт под `...AllSettings`.

Окна подписываются на `Value.PropertyChanged` и подтягивают изменения из памяти.

## Чек-лист: добавить настройку

1. **Модель** — добавь свойство в `StateSettings` / `ViewSettings` / соответствующую модель с `INotifyPropertyChanged` через `SetField`. Перечисления держи в отдельном файле в `ZaggyCode.Core.Data.Enums`.
2. **Default** — задай значение в `appsettings.json` → `DefaultStateSettings.Settings` / `DefaultViewSettings.Settings` / соответствующую секцию.
3. **Окно настроек** — добавь поле в нужную ViewModel (`AppearanceSettingsViewModel` и т.д.):
   - реактивное свойство и «оригинал» для отслеживания изменений (`_original...`);
   - включи `nameof(...)` в `WhenAnyPropertyChanged`, `LoadFromViewSettings`, `ResetToDefaults`, `AcceptChanges` и `UpdateHasChanges` (или их аналоги для конкретной модели/хранилища).
4. **UI настроек** — добавь контрол в соответствующую вьюху (`AppearanceSettingsView.axaml`, `GeneralSettingsView` и т.д.).
5. **Верхнее меню** — добавь `MenuItem` в оба меню (`full-menu` **и** `compact-menu`) в `MainWindow.axaml`, привязав к команде/свойству `MainWindowViewModel`. См. «Главное правило».
6. **ViewModel окна** — заведи реактивное свойство в `MainWindowViewModel`, инициализируй из `stateSettingsStorage.Value` / `viewSettingsStorage.Value` / т.д., подпишись на изменения и синхронизируй обратно.
7. **MessageBus** — если настройку можно менять из нескольких мест, заведи `...ChangedMessage` (или используй существующий `SettingsSavedMessage`) в `ViewModels/Common/Messages`, слушай его в `MainWindowViewModel` и отправляй из `SettingsViewModel`.
8. **Сборка** — `dotnet build`.

## Где что лежит

- Сообщения — `src/desktop/ZaggyCode.Avalonia/ViewModels/Common/Messages/`.
- Конвертеры для отображения enum в настройках — `src/desktop/ZaggyCode.Avalonia/Views/Converters/` (например `SidebarPositionToTextConverter`).
- Стили настроек — `src/desktop/ZaggyCode.Avalonia/Views/Styles/Settings/`.
- Вьюхи настроек — `src/desktop/ZaggyCode.Avalonia/Views/UserControls/*SettingsView.axaml`.
