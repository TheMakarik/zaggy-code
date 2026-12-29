# Стиль C#-кода

Правила написания C# в ZaggyCode (всё, что не относится к Avalonia UI — UI-правила в скилле `avalonia-styling`).

## Главный принцип

Пиши современный, лаконичный и читаемый C#. При изменении существующего файла в первую очередь поддерживай его текущий стиль, а не ломай его ради формальных правил. Главное — единообразие внутри файла. Не превращай правку в рефакторинг ради рефакторинга.

## Язык и платформа

- Целевая платформа — .NET (последняя стабильная версия, поддерживаемая проектом).
- Используй возможности современного C#: file-scoped namespaces, primary constructors, pattern matching, switch expressions, null-conditional операторы, collection expressions, target-typed `new`, ключевое слово `field` (C# 14).
- Проект собирается с `TreatWarningsAsErrors=true`.

## `var`

**По умолчанию используй `var`** везде, где тип переменной очевиден из правой части выражения.

```csharp
// Хорошо
var user = await storage.LoadAsync();
var name = user.Name;
var sum = Calculate(a, b);
```

**Исключение — collection expressions.** Для них указывай явный тип коллекции, чтобы читатель сразу видел её вид.

**Исключение — адаптация под файл.** Если класс полностью написан без `var` (явные типы везде), при изменении такого класса **поддерживай его стиль**. Не внедряй `var` насильно и не переписывай существующие строки только ради `var`.

## Проверка на `null`

Используй `is null` / `is not null` вместо `== null` / `!= null`.

```csharp
// Хорошо
if (value is null)
    return;

if (items is not null)
    Process(items);

// Плохо
if (value == null)
    return;

if (items != null)
    Process(items);
```

## Защитные проверки

Не добавляй `ArgumentNullException.ThrowIfNull`, `ArgumentException.ThrowIfNullOrWhiteSpace` и подобные проверки без реальной необходимости. Проверка оправдана на публичной границе, где ошибка должна возникнуть в месте вызова, а не позже.

## Условия

**Длинное или составное условие обязано быть вынесено в статический метод с понятным именем.** Условие в `if` / `while` / `?:` / `when` должно читаться как утверждение о предметной области, а не как разбор внутренностей.

Выносить обязательно, если условие:

- содержит `&&` или `||` (любое количество);
- содержит составной pattern matching (`is { A: ..., B: ... }`, `is X and Y`, `is X or Y`, списки/свойства в паттерне);
- длиннее одной простой проверки и требует вдумчивого чтения;
- требует комментария, чтобы объяснить, что оно проверяет;
- повторяется в двух и более местах.

### Как выносить

Метод должен быть **статическим**, приватным (или `internal`, если нужен тестам) и называться как утверждение:

- `IsCopyable(property)`
- `ShouldSkipFlash(waitBeforeFlash, pendingFlash)`
- `HasVisibleOwnedWindows(window)`
- `IsInteractiveControl(source)`

```csharp
// Плохо — длинное условие с && и ||
if (source is Visual visual &&
    (visual.FindAncestorOfType<MenuItem>() is not null ||
     visual.FindAncestorOfType<Button>() is not null ||
     visual.FindAncestorOfType<ComboBox>() is not null))
    return;

// Хорошо — статический предикат с говорящим именем
if (IsInteractiveControl(source))
    return;

private static bool IsInteractiveControl(object? source)
{
    if (source is not Visual visual)
        return false;

    return visual.FindAncestorOfType<MenuItem>() is not null
           || visual.FindAncestorOfType<Button>() is not null
           || visual.FindAncestorOfType<ComboBox>() is not null;
}
```

```csharp
// Плохо
if (property is { CanRead: true, CanWrite: true } &&
    property.GetIndexParameters().Length == 0)
    Copy(property);

// Хорошо
foreach (var property in type.GetProperties().Where(IsCopyable))
    Copy(property);

private static bool IsCopyable(PropertyInfo property)
{
    if (property.GetIndexParameters().Length > 0)
        return false;

    return property is { CanRead: true, CanWrite: true };
}
```

### Почему статический

- Предикат не зависит от состояния экземпляра — его проще читать и тестировать.
- Если для проверки нужно состояние, передай его параметрами, а не читай поля.
- Исключение: проверка, которой действительно нужен экземпляр (например, кэш или настройка), может быть обычным приватным методом.

### Границы

- Одиночное сравнение (`size > 0`, `name is null`, `flag`) выносить не нужно.
- Внутри вынесенного метода `&&` / `||` допустимы — правило про чтение с места вызова.
- Метод-предикат не должен иметь побочных эффектов.
- Правило распространяется на `when` в `switch`, тернарные операторы и LINQ-предикаты.

### Чек-лист по условиям

- [ ] В `if` / `while` / `?:` / `when` нет `&&` и `||`.
- [ ] Нет составного pattern matching в условии.
- [ ] Условие вынесено в статический метод с именем-вопросом.
- [ ] Имя объясняет смысл без комментария и деталей реализации.

## Фигурные скобки и вложенность

- Если тело `if` / `else` / `for` / `while` / `foreach` состоит из одной строки, **не оборачивай его в фигурные скобки**.

```csharp
if (count > 0)
    Process(count);

foreach (var item in items)
    writer.Write(item);
```

- Избегай лишней вложенности: используй ранний `return`, `continue` и `break`, когда это упрощает чтение.

```csharp
// Хорошо
if (value is null)
    return default;

return value.Transform();

// Плохо
if (value is not null)
{
    return value.Transform();
}
else
{
    return default;
}
```

- Не углубляй код глубже **3 табуляций** от объявления класса. **4 табуляции** допустимы как редкое исключение, **5 и больше — запрещены**. Если не помещаешься в лимит — вынеси часть логики в отдельный метод.
- Правила про `{}` и лаконичность применяются в разумных пределах: если класс использует исключительно блочный стиль, не ломай его ради единообразия.

## Порядок объявлений в классе

Придерживайся порядка: поля → конструкторы → свойства → события → методы. Primary constructor считается конструктором и находится в заголовке класса.

## Именование

- `PascalCase` — классы, интерфейсы, методы, свойства, публичные поля, enum-ы, namespace-ы.
- `camelCase` — локальные переменные, параметры, приватные поля.
- `_camelCase` — приватные поля класса.
- Интерфейсы начинаются с `I`.
- Асинхронные методы заканчиваются на `Async`.
- **Не используй сокращения** в именах переменных, параметров, полей, свойств и методов: `directory`, а не `dir`; `options`, а не `opts`; `buffer`, а не `buf`; `configuration`, а не `config`.
- Допускаются только общепринятые аббревиатуры: `db` для database, `id` для идентификатора, `ui` для пользовательского интерфейса в контекстах, где это стандарт.

## Модификаторы

- Явно указывай `private` для членов класса.
- Указывай `readonly` для полей, которые не изменяются после инициализации.
- Предпочитай `sealed` классам, которые не проектируются для наследования.

## Коллекции

### Тип в сигнатурах: не отдавай лишнего

Выбирай тип параметра или возврата по тому, что реально нужно потребителю:

- **Только чтение** (перебрать, посчитать, прочитать по индексу) — `IReadOnlyCollection<T>`, а если нужен доступ по индексу — `IReadOnlyList<T>`.
- **Только LINQ-цепочка** — `IEnumerable<T>`, но только если перечисление гарантированно одноразовое.
- **Возможно повторное перечисление** (несколько LINQ-операторов, `Count()`/`Any()` + `foreach`, повторный `foreach`) — `ICollection<T>`/`IReadOnlyCollection<T>` (или один раз материализуй), чтобы не было двойного перечисления.
- **Изменение** (`Add`/`Remove`/`Clear`) — `ICollection<T>`/`IList<T>`/`IDictionary<TKey,TValue>` либо конкретный тип, если он нужен снаружи.

Не отдавай `List<T>`/`Dictionary<TKey,TValue>`, если потребителю достаточно интерфейса.

```csharp
// Хорошо — коллекция только читается
public IReadOnlyCollection<ThemeColorEntry> Colors { get; }

// Хорошо — одноразовое LINQ-перечисление
public IEnumerable<ThemeMetadata> Themes => _cache.Values;

// Хорошо — перечисление возможно несколько раз
public IReadOnlyCollection<ThemeMetadata> Themes { get; }

// Плохо — наружу отдаётся конкретный List без необходимости
public List<ThemeColorEntry> Colors { get; }
```

### Двойное перечисление

Если по `IEnumerable<T>` идёт больше одного прохода (несколько LINQ, `Any()` + `foreach`, `Count()` + доступ), материализуй один раз или прими `IReadOnlyCollection<T>`.

```csharp
// Плохо — source перечисляется дважды
if (source.Any())
    foreach (var item in source)
        Process(item);

// Хорошо
var items = source as IReadOnlyCollection<Item> ?? source.ToList();
if (items.Count > 0)
    foreach (var item in items)
        Process(item);
```

### Пустые коллекции и collection expressions

- Для пустых коллекций используй `[]` вместо `new List<T>()` и `Array.Empty<T>()`.
- Collection expressions (`[...]`) — исключение из правила `var`: указывай явный тип, чтобы читатель сразу видел вид коллекции.

```csharp
// Хорошо
int[] numbers = [1, 2, 3];
List<string> items = [];
Dictionary<int, string> map = [];
Span<char> buffer = ['a', 'b', 'c'];

// Плохо
var numbers = [1, 2, 3];
var items = new List<string>();
var map = new Dictionary<int, string>();
```

### Потокобезопасные коллекции

Обычные `List<T>`/`Dictionary<TKey,TValue>` не потокобезопасны. Если коллекция читается или пишется из нескольких потоков:

- `ConcurrentDictionary<TKey,TValue>`, `ConcurrentQueue<T>`, `ConcurrentBag<T>`, `ConcurrentStack<T>` — параллельный доступ без внешней блокировки.
- `ImmutableArray<T>`/`ImmutableDictionary<TKey,TValue>` — когда нужно отдавать неизменяемый снимок.
- `FrozenDictionary<TKey,TValue>`/`FrozenSet<T>` — справочники, созданные один раз и только читаемые (быстрее обычных).
- `BlockingCollection<T>`/`Channel<T>` — producer/consumer.

Не оборачивай обычную коллекцию в `lock`, если подходит concurrent/immutable.

```csharp
// Хорошо — параллельные записи
private readonly ConcurrentDictionary<string, ThemeMetadata> _themes = new(StringComparer.Ordinal);

// Плохо — lock поверх обычного словаря, когда есть ConcurrentDictionary
private readonly Dictionary<string, ThemeMetadata> _themes = [];
private readonly object _gate = new();
```

### LINQ

- Используй LINQ для декларативных преобразований, но не злоупотребляй: если запрос становится нечитаемым, разбей его или используй цикл.
- Материализуй (`ToList`/`ToArray`) осознанно: это один проход, но и аллокация.
- Не смешивай LINQ с побочными эффектами в `Select`.

### Чек-лист по коллекциям

- [ ] Тип параметра или возврата минимально достаточный: `IReadOnlyCollection`/`IReadOnlyList` для чтения, `ICollection`/`IList`/`IDictionary` для изменения.
- [ ] Нет двойного перечисления `IEnumerable<T>`.
- [ ] Пустые коллекции — `[]`, не `new List<T>()`/`Array.Empty<T>()`.
- [ ] Collection expressions — с явным типом.
- [ ] Для многопоточного доступа — concurrent/immutable/frozen коллекция, а не `lock` поверх `List<T>`.

## Асинхронность

- Всегда используй `async`/`await`.
- Избегай `.Result`, `.Wait()` и синхронных блокировок в асинхронном коде.
- Не лови исключения без причины. Если ловишь — обрабатывай, логируй или объясняй в комментарии, почему подавляешь.

## Комментарии

- Комментарии объясняют *почему*, а не *что*.
- Не оставляй закомментированный код.
- **Не пиши XML-документацию.**

## Структура файлов

- **Категорически запрещается создавать подклассы (вложенные классы)** внутри других классов.
- **Запрещается размещать более одного публичного класса в одном файле.**
- **Имя файла должно строго соответствовать имени публичного класса**, который в нём содержится.
- Вспомогательные типы (`enum`, `record`, `struct`) могут быть размещены в том же файле, только если они тесно связаны с основным классом и используются исключительно им.

```csharp
// Хорошо — файл UserService.cs
public sealed class UserService
{
    // ...
}

// Плохо — файл UserService.cs с двумя классами
public sealed class UserService
{
    // ...
}

public sealed class UserValidator
{
    // ...
}

// Плохо — вложенный класс
public sealed class UserService
{
    private sealed class InnerHelper
    {
        // ...
    }
}
```

### Интерфейсы

В интерфейсах члены объявляются подряд, без пустых строк между методами, свойствами, событиями и другими объявлениями.

```csharp
// Хорошо
public interface IRobotController
{
    IRobotExecutor Executor { get; set; }
    void MoveUp();
    bool IsWallFromUp();
}

// Плохо
public interface IRobotController
{
    IRobotExecutor Executor { get; set; }

    void MoveUp();

    bool IsWallFromUp();
}
```

## Чек-лист

- [ ] `var` везде, где тип очевиден; исключения — collection expressions и файл без `var`.
- [ ] `is null` / `is not null` вместо сравнений с `null`.
- [ ] Нет лишних защитных проверок аргументов.
- [ ] Составные условия вынесены в статические предикаты.
- [ ] Однострочные тела без фигурных скобок; вложенность не глубже 3 табуляций.
- [ ] Нет сокращений в именах.
- [ ] Явные `private`, `readonly`, `sealed` где уместно.
- [ ] Коллекции по минимально достаточному интерфейсу, без двойного перечисления, пустые — `[]`.
- [ ] `async`/`await` без `.Result`/`.Wait()`.
- [ ] Комментарии только «почему»; нет закомментированного кода и XML-документации.
- [ ] Один публичный класс в файле, имя совпадает, вложенных классов нет.
- [ ] Члены интерфейса без пустых строк между собой.
