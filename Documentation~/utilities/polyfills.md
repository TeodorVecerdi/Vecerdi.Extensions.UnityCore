---
title: Polyfills
description: .NET APIs that the package adds where the runtime does not have them, such as Guid version 7, throw helpers, generic Enum lookups and LINQ operators.
order: 7
tags: [utilities]
sources:
  - Core/Polyfills/
  - Tests/GuidExtensionsTests.cs
  - Tests/TaskPolyfillsTests.cs
  - Tests/EnumerableExtensionsTests.cs
---

# Polyfills

The package adds a number of APIs from newer .NET versions for projects whose runtime does not
have them. They have the same names and signatures as the .NET ones, so code that uses them
reads the same as it would on current .NET, and keeps compiling when the runtime gains the API.

The polyfills are extension members declared in the namespace of the type they extend: `System`,
`System.Diagnostics`, `System.IO`, `System.Linq` and `System.Threading.Tasks`. They are in the
`Vecerdi.Extensions.Core` assembly. A file that imports the namespace can call them:

```csharp
using System;
using System.Collections.Generic;

public sealed class Inventory {
    private readonly List<string> m_Items;

    public Inventory(string ownerName, int capacity, IReadOnlyList<string> startingItems) {
        ArgumentException.ThrowIfNullOrEmpty(ownerName);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        ArgumentNullException.ThrowIfNull(startingItems);

        Id = Guid.CreateVersion7();
        OwnerName = ownerName;
        m_Items = new List<string>(startingItems);
    }

    public Guid Id { get; }
    public string OwnerName { get; }
}
```

## What is public

Everything on this page is public and can be used from your code, with two exceptions that
exist for the package's own code:

- `StackTraceHiddenAttribute` (in `System.Diagnostics`) is internal.
- `JetBrainsAnnotations.cs` has a copy of the `JetBrains.Annotations` attributes that Unity does
  not ship, such as `[StructuredMessageTemplate]` and `[ValueRange]`. These are public. Unity
  ships the common ones (`[Pure]`, `[CanBeNull]`, `[UsedImplicitly]` and others) in
  `UnityEngine.CoreModule`, and the copy leaves those out so that the two do not clash. The three
  that the engine-free assembly needs for itself, `CanBeNullAttribute`,
  `ContractAnnotationAttribute` and `NoEnumerationAttribute`, are internal.

## When a polyfill is compiled

Most polyfills are compiled only when the project targets a runtime older than the .NET version
that introduced the API. A project that targets .NET Standard 2.1 gets all of them. On a newer
target, a call binds to the runtime's own API.

| Polyfill | Compiled when the target is older than |
|---|---|
| `Enum.GetValues<TEnum>`, `Enum.GetNames<TEnum>` | .NET 5 |
| `DistinctBy`, `MaxBy`, `StackTraceHiddenAttribute` | .NET 6 |
| The throw helpers | .NET 8 |
| `Index`, span `Split` and `SplitAny` | .NET 9 |
| `Guid.CreateVersion7`, `Stopwatch.GetElapsedTime`, `Stream.ReadExactly`, `Task.WaitAsync` | Always compiled |

The last row has no condition. On a runtime that has its own member with the same name, the
compiler picks the runtime's member, because a type's own members are chosen before extension
members.

## Guid version 7

A version 7 GUID starts with a timestamp, so the GUIDs sort roughly in the order they were
created. This suits database keys.

| Member | Description |
|---|---|
| `Guid.CreateVersion7()` | Creates a version 7 GUID from the current time |
| `Guid.CreateVersion7(DateTimeOffset)` | Creates a version 7 GUID from the given time. Throws `ArgumentOutOfRangeException` for a time before the Unix epoch |

The first 48 bits are the timestamp in Unix milliseconds. The rest, apart from the version and
variant bits, is random.

## Throw helpers

These are static methods on the exception types that check an argument and throw. The parameter
name in the exception is taken from the argument expression, so you do not pass it.

| Member | Description |
|---|---|
| `ArgumentNullException.ThrowIfNull(argument)` | Throws `ArgumentNullException` if the argument is `null`. Overloads take `object?`, a `T` constrained to `class`, and an `IntPtr`, which counts as null when it is `IntPtr.Zero` |
| `ArgumentException.ThrowIfNullOrEmpty(string?)` | Throws `ArgumentNullException` for `null` and `ArgumentException` for an empty string |
| `ArgumentException.ThrowIfNullOrWhiteSpace(string?)` | Throws `ArgumentNullException` for `null` and `ArgumentException` for a string that is empty or only white space |
| `ArgumentOutOfRangeException.ThrowIfZero(value)` | Throws if the value is zero |
| `ArgumentOutOfRangeException.ThrowIfNegative(value)` | Throws if the value is below zero |
| `ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value)` | Throws if the value is zero or below |
| `ArgumentOutOfRangeException.ThrowIfEqual(value, other)`, `ThrowIfNotEqual(value, other)` | Throws if the two are equal, or if they are not. `T` has to implement `IEquatable<T>` |
| `ArgumentOutOfRangeException.ThrowIfGreaterThan(value, other)`, `ThrowIfGreaterThanOrEqual`, `ThrowIfLessThan`, `ThrowIfLessThanOrEqual` | Throws if the comparison holds. `T` has to implement `IComparable<T>` |
| `ObjectDisposedException.ThrowIf(bool, object)` | Throws `ObjectDisposedException` with the instance's type name if the condition is `true` |
| `ObjectDisposedException.ThrowIf(bool, Type)` | The same, with the given type's name |

`ThrowIfZero`, `ThrowIfNegative` and `ThrowIfNegativeOrZero` have overloads for `int`, `long`,
`float` and `double` only. .NET declares them for any number type. A `short` or `byte` argument
converts to `int`, but a `decimal` argument does not compile.

The methods carry the same nullability attributes as the .NET ones. After
`ArgumentNullException.ThrowIfNull(x)`, the compiler treats `x` as not null.

## Enum values and names

| Member | Description |
|---|---|
| `Enum.GetValues<TEnum>()` | Returns the enum's values as a `TEnum[]` |
| `Enum.GetNames<TEnum>()` | Returns the names of the enum's values as a `string[]` |

```csharp
foreach (var slot in Enum.GetValues<EquipmentSlot>()) {
    // ...
}
```

## Stopwatch

`Stopwatch.GetElapsedTime` turns timestamps from `Stopwatch.GetTimestamp()` into a `TimeSpan`.
Timing something this way does not allocate a `Stopwatch`.

| Member | Description |
|---|---|
| `Stopwatch.GetElapsedTime(long)` | The time from the given timestamp until now |
| `Stopwatch.GetElapsedTime(long, long)` | The time between two timestamps |

```csharp
using System.Diagnostics;

var start = Stopwatch.GetTimestamp();
inventory.Sort();
var elapsed = Stopwatch.GetElapsedTime(start);
```

## Stream

`stream.ReadExactly(Span<byte>)` reads until the span is full. It throws `EndOfStreamException`
if the stream ends first. `Stream.Read` on its own may return fewer bytes than the span holds.

## Task

`task.WaitAsync(CancellationToken)` returns a task that completes when the original task
completes or when the token is cancelled, whichever is first. It is available for `Task` and
`Task<TResult>`. Only this overload exists. The .NET overloads that take a timeout are not
provided.

- If the token is cancelled first, the returned task is cancelled. Awaiting it throws
  `OperationCanceledException` with that token.
- Cancelling the wait does not cancel or otherwise affect the original task.
- If the original task is already complete, or the token can never be cancelled, the original
  task itself is returned.
- A result or exception from the original task is passed through.

> [!NOTE]
> A cancelled wait stays attached to the original task until that task completes. Do not use
> `WaitAsync` on a task that may never complete.

## LINQ operators and span splitting

- `EnumerablePolyfills` (namespace `System.Linq`): `Index`, `DistinctBy` and `MaxBy`. They
  behave like the .NET methods of the same names: `Index` pairs each element with its position,
  `DistinctBy` keeps the first element for each key, and `MaxBy` returns the element with the
  largest key.
- `MemoryExtensionsPolyfills` (namespace `System`): `Split` and `SplitAny` over spans. See
  [Span extensions](../extensions/span-extensions.md).

| Member | Description |
|---|---|
| `Index()` | Returns each element as an `(int Index, TSource Item)` tuple |
| `DistinctBy(keySelector)` | Returns the first element for each key, in source order. Takes an optional `IEqualityComparer<TKey>`. Throws `ArgumentNullException` if the source or the selector is `null` |
| `MaxBy(keySelector)` | Returns the element with the largest key, and the first such element when several have it. Takes an optional `IComparer<TKey>` |

`MaxBy` on an empty sequence returns `null` when the element type is a reference type or a
nullable value type. For any other value type it throws `InvalidOperationException`.

```csharp
using System.Linq;
using UnityEngine;

foreach (var (index, item) in items.Index()) {
    Debug.Log($"{index}: {item.Name}");
}

var onePerCategory = items.DistinctBy(item => item.Category);
var heaviest = items.MaxBy(item => item.Weight);
```

## See also

- [Span extensions](../extensions/span-extensions.md): `Split` and `SplitAny` over spans.
- [Collection extensions](../collections/collection-extensions.md): the package's own helpers
  for lists, sequences and hash sets.
