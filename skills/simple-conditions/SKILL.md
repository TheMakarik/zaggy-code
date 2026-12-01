# Простые условия

## Правило

**Длинное или составное условие обязано быть вынесено в статический метод с понятным именем.** Условие в `if`/`while`/`?:`/`when` должно читаться как утверждение о предметной области, а не как разбор внутренностей.

Выносить обязательно, если условие:

- содержит `&&` или `||` (любое количество);
- содержит составной pattern matching (`is { A: ..., B: ... }`, `is X and Y`, `is X or Y`, списки/свойства в паттерне);
- длиннее одной простой проверки и требует вдумчивого чтения;
- требует комментария, чтобы объяснить, что оно проверяет;
- повторяется в двух и более местах.

## Как выносить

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

## Почему статический

- Предикат не зависит от состояния экземпляра — его проще читать и тестировать.
- Если для проверки нужно состояние, передай его параметрами, а не читай поля.
- Исключение: проверка, которой действительно нужен экземпляр (например, кэш или настройка), может быть обычным приватным методом.

## Границы

- Одиночное сравнение (`size > 0`, `name is null`, `flag`) выносить не нужно.
- Внутри вынесенного метода `&&`/`||` допустимы — правило про чтение с места вызова.
- Метод-предикат не должен иметь побочных эффектов.
- Правило распространяется на `when` в `switch`, тернарные операторы и LINQ-предикаты.

## Чек-лист

- [ ] В `if`/`while`/`?:`/`when` нет `&&` и `||`.
- [ ] Нет составного pattern matching в условии.
- [ ] Условие вынесено в статический метод с именем-вопросом.
- [ ] Имя объясняет смысл без комментария и деталей реализации.
