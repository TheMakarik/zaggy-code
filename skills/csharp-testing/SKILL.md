
# Тестирование

## Инструменты
- **xUnit** — тестовый фреймворк
- **FakeItEasy** — изоляция зависимостей
- **FluentAssertions** — утверждения
- **AutoFixture** — генерация тестовых данных

## Структура тестового класса
- Наследуй `IDisposable` при необходимости очистки
- Поля зависимостей вверху класса
- Общие фейки инициализируются в конструкторе
- Тестируемый сервис называй **`systemUnderTests`**

## Dummy vs Fake
- **`A.Dummy<T>()`** — для зависимостей, которые нужны конструктору, но не влияют на поведение
- **`A.Fake<T>()`** — для зависимостей, чьё поведение ты настраиваешь

```csharp
// Dummy — без настройки
var logger = A.Dummy<ILogger<UserStorage>>();

// Fake — с настройкой
var options = A.Fake<IOptions<StorageOptions>>();
A.CallTo(() => options.Value).Returns(new StorageOptions { ... });
```

## Генерация данных (AutoFixture)
```csharp
var fixture = new Fixture();
var expectedFontSize = fixture.Create<int>();
var expectedTheme = fixture.Create<string>();
```

## Структура теста
Разделяй на блоки: `// Arrange`, `// Act`, `// Assert`

## Именование
`Действие_Условие_ОжидаемыйРезультат`

```csharp
[Fact]
public async Task LoadAsync_WhenFileCorrupted_DeletesAndCreatesNewFile()
{
    // Arrange
    var logger = A.Dummy<ILogger<UserStorage>>();
    var options = A.Fake<IOptions<StorageOptions>>();
    A.CallTo(() => options.Value).Returns(new StorageOptions { ... });

    var systemUnderTests = new UserStorage(logger, options, _userDefaultMock, _stubProvider);

    // Act
    await systemUnderTests.LoadAsync();

    // Assert
    actualContent.Should().Contain(expectedUser.CodeFontSize.ToString());
}
```

## Утверждения
- Используй FluentAssertions: `.Should().Be(...)`, `.Should().Contain(...)`, `.Should().NotBeNull()`
- Избегай нескольких ассертов без веской причины

## Работа с файловой системой
Используй `TestFileSystem` из `ZaggyCode.Tests.Infrastructure`
Формируй пути через `Path.Join`, а не `Path.Combine`

## Когда запускать тесты

**Тесты запускаются только если изменения затронули код, который покрыт тестами.** Если правка только в UI (XAML, styles, view-models Avalonia, code-behind) — тесты не запускаются.

Покрытые тестами модули (папки `tests/ZaggyCode.Tests`):

| Папка тестов | Что покрывает |
|--------------|---------------|
| `Archiving` | `ZaggyCode.Modules/Archiving` — архивы, чтение/запись метаданных |
| `BackgroundManagement` | `ZaggyCode.Modules/BackgroundManagement` — фоновые задачи |
| `Data` | `ZaggyCode.Modules/Data` — `SettingsStorage`, `TempFolderProvider` |
| `LanguageRuntime/Validation` | валидатор имён функций Python |
| `Languages` | раннеры языков (`LanguageRunner`, `PythonLanguageRunner`) |
| `RobotGameCore` | `ZaggyCode.Modules/RobotGameCore` — движок, исполнитель, карта |
| `Theming` | `ZaggyCode.Modules/Theming` — каталог/создание/копирование/редактор тем, сериализация метаданных |

Запуск: `dotnet test tests/ZaggyCode.Tests` (или `--filter` по папке).

## Обновление этого скилла

**Любое изменение набора тестов или покрываемых модулей обязывает обновить таблицу выше** в том же изменении. Добавил новый тестовый класс/папку — добавь строку; удалил тесты — убери строку; изменил зону ответственности модуля — поправь описание.
