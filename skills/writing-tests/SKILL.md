# Написание тестов

Правила придумывания, структуры и запуска тестов.

## Стек

Целевой стек (пока только в скилле; миграция существующих тестов — отдельная задача):

- **TUnit** — тестовый фреймворк и встроенные утверждения (`Assert.That`, `Assert.Throws`, `Assert.ThrowsAsync`).
- **TUnit.Mocks** — изоляция зависимостей (мок-фреймворк из TUnit).
- **Bogus** — генерация тестовых данных (`Faker<T>`, `RuleFor`, `Generate`, `Randomizer.Seed`).

## Как придумывать тесты

### 1. Изучи интерфейс до реализации

- Рассматривай **интерфейс ДО написания его реализации**. Можешь создать пустой класс без логики.
- Если по интерфейсу, поведению или границам появились вопросы — уточни их через скилл `ask-questions`.
- Сначала пойми основную логику (главную фичу) самого интерфейса, затем каждого метода, который будешь тестировать.

### 2. Категории тестов

В тестовом файле заведи статический класс с константами (строки):

```csharp
public static class TestCategories
{
    public const string CoreLogic = "Core logic test";
    public const string CornerLogic = "Corner logic test";
}
```

- **`TestCategories.CoreLogic`** (`"Core logic test"`) — тесты основной фичи класса.
- **`TestCategories.CornerLogic`** (`"Corner logic test"`) — тесты граничных случаев.

Категория ставится атрибутом TUnit:

```csharp
[Test]
[Category(TestCategories.CoreLogic)]
public async Task CompressAsync_WhenFolderHasFiles_ArchiveContainsSameFiles()
{
    // ...
}
```

### 3. CoreLogic — основная фича

- Тесты с категорией `TestCategories.CoreLogic` должны убеждаться в работе **основной фичи** класса.
- **Один ассерт на тест ВСЕГДА** — один тест проверяет ровно одно что-то.
- Категории `CoreLogic` / `CornerLogic` делятся **по каждому тестируемому методу**, а не по интерфейсу целиком. Сначала пойми основную логику интерфейса.

Пример. `IArchiveCompressor` содержит один метод:

```csharp
public Task CompressAsync(string pathToArchive, string folderToCompress);
```

Метод принимает путь к архиву и папку, которая будет сжата. Основная задача — создание архива, значит проверяем целостность архива:

1. Проверим целостность файлов внутри архива.
2. Проверим целостность папок внутри архива.
3. Проверим целостность файлов внутри папок внутри архива.
4. Проверим целостность папок внутри папок внутри архива.

Это и есть тесты секции/категории `CoreLogic` — по одному тесту с одним ассертом на каждую проверку.

### 4. CornerLogic — только возможные граничные случаи

- Вторая категория — `TestCategories.CornerLogic`: возможные граничные случаи.
- Изучи весь код, где интерфейс **планируется** и **уже применяется**, чтобы понять, какие случаи реально возможны.
- Если из кода видно, что граничный случай **невозможен** (например, `folderToCompress` не может не существовать, быть удалена или потерять права, потому что программу/папку создаёт сама программа) — это ошибочный случай, который должен приводить к падению программы, **его тестировать не надо**.
- Если граничный случай возможен (например, архив на пути `pathToArchive` уже может существовать), но поведение из кода не очевидно — уточни через `ask-questions`, что должно происходить, и напиши `CornerLogic`-тесты, покрывающие **все возможные** граничные случаи.
- Эти тесты должны покрывать все граничные случаи, которые действительно могут произойти, и только их.

### 5. Проверка и отчёт

- Затем пройдись по всем аннотациям (`#:NO_AI`, `#:WARN_AI`, без аннотации — см. `ai-permissions`) и убедись, что тесты правильные и ничего не нарушают.
- Если работаешь не над фичей в целом, а над отдельным классом — **список названий тестов озвучивается в конечном ответе**.
- При большом количестве тестов рекомендуется разбивать файл на секции, где секция — проверка каждого метода отдельно.
- При наличии JetBrains Rider и включённом `rider-mcp` можно использовать его.

## Структура тестового класса

- Наследуй `IDisposable` / `IAsyncDisposable`, если нужна очистка.
- Поля зависимостей — вверху класса.
- Общие моки инициализируй в конструкторе.
- Тестируемый сервис называй **`systemUnderTests`**.
- Разделяй тест на блоки `// Arrange`, `// Act`, `// Assert`.
- Именование теста: `Действие_Условие_ОжидаемыйРезультат`.

```csharp
[Test]
[Category(TestCategories.CoreLogic)]
public async Task LoadAsync_WhenFileCorrupted_DeletesAndCreatesNewFile()
{
    // Arrange
    var systemUnderTests = CreateSystemUnderTests();

    // Act
    await systemUnderTests.LoadAsync();

    // Assert
    await Assert.That(actualContent).Contains(expectedViewSettings.CodeTheme);
}
```

## TUnit: атрибуты и утверждения

- Тесты помечаются `[Test]`, категории — `[Category(TestCategories.CoreLogic)]`.
- Методы обычно `async Task`.
- Утверждения — через `await Assert.That(actual)...`:
  - `await Assert.That(actual).IsEqualTo(expected)`;
  - `await Assert.That(value).IsNull()` / `.IsNotNull()` / `.IsTrue()` / `.IsFalse()`;
  - `await Assert.That(collection).IsEmpty()` / `.IsNotEmpty()` / `.Contains(item)`;
  - исключения: `Assert.Throws<T>(() => ...)` для синхронных, `await Assert.ThrowsAsync<T>(() => ...)` или `await Assert.That(async () => await ...).Throws<T>()` для асинхронных.
- **Один ассерт на тест**: не используй цепочки `.And` с несколькими проверками и не пиши несколько `Assert.That` в одном тесте; один тест — ровно одна проверяемая вещь.
- Для фильтрации по категории используй TUnit-синтаксис `--treenode-filter "/*/*/*/*[Category=...]"` (обычный `--filter` из VSTest TUnit не поддерживает).

## TUnit.Mocks: изоляция зависимостей

- Создание мока: `var dependency = IDependency.Mock();` (source-generated расширение) или `Mock.Of<IDependency>()` / `Mock.Of<IService, IOther>()` для нескольких интерфейсов; экземпляр — `dependency.Object` (или сам `dependency` через неявное преобразование).
- Настройка поведения:
  ```csharp
  var options = IOptions<StorageOptions>.Mock();
  options.Value.Returns(new StorageOptions { ... });

  var gateway = IPaymentGateway.Mock();
  gateway.ChargeAsync(Any<decimal>()).Returns(new ChargeResult(Success: true));
  ```
- Проверка вызовов:
  ```csharp
  gateway.ChargeAsync(99.99m).WasCalled(Times.Once);
  gateway.ChargeAsync(Any<decimal>()).WasNeverCalled();
  gateway.VerifyNoOtherCalls();
  ```
- Матчеры: `Any<T>()`, `Any()`, `Is<T>(x => ...)`, `IsIn(...)`, `IsNotNull<T>()`.
- Для зависимостей, которые нужны конструктору, но не влияют на поведение, достаточно мока без настройки (или `Mock.Of<T>()`).
- Есть готовые помощники вроде `Mock.Logger<T>()` и `Mock.HttpClient(...)`, если они подходят под задачу.

## Bogus: генерация данных

```csharp
Randomizer.Seed = new Random(1338); // при необходимости детерминированности

var faker = new Faker<ViewSettings>()
    .RuleFor(settings => settings.CodeFontSize, f => f.Random.Number(8, 32))
    .RuleFor(settings => settings.CodeTheme, f => f.PickRandom("Primus", "Tero", "Viola", "Brilla"));

var settings = faker.Generate();
```

- Используй `new Faker<T>()` + `.RuleFor(...)` + `.Generate()` / `.Generate(count)`.
- `Randomizer.Seed` задаёт повторяемость данных.
- Не придумывай зависимости и данные вручную там, где удобнее сгенерировать их через Bogus.

## Работа с файловой системой

- Формируй пути через `Path.Join`, а не `Path.Combine`.

## Когда запускать тесты

**Тесты запускай только если изменения могли потенциально изменить их результат** — то есть затронут код, покрытый тестами, или сами тесты. Если правка только в UI (XAML, styles, view-models Avalonia, code-behind), документации, скиллах или конфигах, не влияющих на тестируемую логику — тесты не запускаются.

Покрытые тестами модули (папки `tests/ZaggyCode.Tests`):

| Папка тестов | Что покрывает |
|--------------|---------------|
| `Archiving` | `ZaggyCode.Modules/Archiving` — архивы, чтение/запись метаданных |
| `BackgroundManagement` | `ZaggyCode.Modules/BackgroundManagement` — фоновые задачи |
| `Data` | `ZaggyCode.Modules/Data` — `SettingsStorage`, `TempFolderProvider` |
| `LanguageRuntime/Validation` | валидатор имён функций Python |
| `Languages` | раннеры языков (`LanguageRunner`, `PythonLanguageRunner`) |
| `RobotGameCore` | `ZaggyCode.Modules/RobotGameCore` — движок, исполнитель, карта, валидаторы |
| `Theming` | `ZaggyCode.Modules/Theming` — каталог/создание/копирование/редактор тем, сериализация метаданных |

Запуск: `dotnet test tests/ZaggyCode.Tests` (при необходимости с фильтром).

## Обновление этого скилла

**Любое изменение набора тестов или покрываемых модулей обязывает обновить таблицу выше** в том же изменении. Добавил новый тестовый класс/папку — добавь строку; удалил тесты — убери строку; изменил зону ответственности модуля — поправь описание.
