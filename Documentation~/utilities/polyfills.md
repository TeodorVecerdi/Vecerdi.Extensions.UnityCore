---
title: Polyfills
description: Backfilled BCL APIs — Guid v7, throw helpers, generic Enum lookups, Stopwatch and Stream additions, LINQ operators and span splitting.
order: 7
tags: [utilities]
sources:
  - Core/Polyfills/
  - Tests/GuidExtensionsTests.cs
---

# Polyfills

Unity's scripting runtime is not modern .NET: several BCL APIs the repository's code style
leans on simply don't exist there. The `Core/Polyfills/` folder backfills them using C# 14
extension members, declared in the *original* BCL namespaces (`System`, `System.Diagnostics`,
`System.IO`, `System.Linq`) — so a call like `ArgumentNullException.ThrowIfNull(x)` compiles and reads exactly
as it would on modern .NET, and the code needs no changes if the runtime ever catches up. You
don't import anything special to use them; referencing the package is enough.

## Guid version 7

`GuidExtensions` adds the static factories `Guid.CreateVersion7()` and
`Guid.CreateVersion7(DateTimeOffset timestamp)`, producing RFC 9562 version 7 GUIDs: the first
48 bits carry the timestamp's Unix epoch milliseconds, the version nibble is `7`, the variant
bits are the standard `10xx`, and the rest is random. Because the prefix is a timestamp,
version 7 GUIDs generated over time sort roughly chronologically — the usual reason to prefer
them over `Guid.NewGuid()` for database keys.

```csharp
var id = Guid.CreateVersion7(); // uses DateTimeOffset.UtcNow

// Or pin the timestamp explicitly:
var at = Guid.CreateVersion7(DateTimeOffset.UtcNow);
```

The timestamp overload throws `ArgumentOutOfRangeException` for timestamps before the Unix
epoch. The format — millisecond prefix, version nibble, variant bits, and the pre-epoch throw —
is covered by `Tests/GuidExtensionsTests.cs`.

## Throw helpers

`ThrowHelpers` mirrors the modern BCL's guard-clause APIs as extension members on the exception
types themselves. Every guard takes a `[CallerArgumentExpression]` parameter name, so the thrown
exception names the offending argument without you spelling it out:

```csharp
public void Configure(string name, int capacity, IReadOnlyList<string> tags) {
    ArgumentException.ThrowIfNullOrEmpty(name);
    ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
    ArgumentNullException.ThrowIfNull(tags);
    // ...
}
```

| Guard | Description |
|---|---|
| `ArgumentNullException.ThrowIfNull(argument)` | Throws when null; overloads for `object?`, a generic `T : class`, and `IntPtr` (throws on `IntPtr.Zero`) |
| `ArgumentException.ThrowIfNullOrEmpty(string?)` | `ArgumentNullException` when null, `ArgumentException` when empty |
| `ArgumentException.ThrowIfNullOrWhiteSpace(string?)` | Same, also rejecting whitespace-only strings |
| `ArgumentOutOfRangeException.ThrowIfZero(value)` | Overloads for `int`, `long`, `float`, `double` |
| `ArgumentOutOfRangeException.ThrowIfNegative(value)` | Same four numeric overloads |
| `ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value)` | Same four numeric overloads |
| `ArgumentOutOfRangeException.ThrowIfEqual(value, other)` / `ThrowIfNotEqual(...)` | Generic over `IEquatable<T>` |
| `ArgumentOutOfRangeException.ThrowIfGreaterThan(value, other)` / `ThrowIfGreaterThanOrEqual(...)` / `ThrowIfLessThan(...)` / `ThrowIfLessThanOrEqual(...)` | Generic over `IComparable<T>` |
| `ObjectDisposedException.ThrowIf(condition, instance)` | Throws when `condition` is true, naming the instance's type; an overload takes a `Type` directly |

Two deviations from the modern BCL are worth knowing. The numeric range guards are fixed
overloads for the four common numeric types rather than generic math (`INumberBase<T>` doesn't
exist on this runtime), and every guard is annotated with both `[StackTraceHidden]` and Unity's
`[HideInCallstack]`, so the helper frames stay out of Unity console call stacks — a thrown
guard points at your method, not at the polyfill. The nullability annotations (`[NotNull]`,
`[DoesNotReturnIf]`) flow into the compiler's null analysis just like the real APIs.

## Enum values and names

`EnumExtensions` adds the generic overloads `Enum.GetValues<TEnum>()` and
`Enum.GetNames<TEnum>()`, replacing the cast-and-copy dance the untyped versions force:

```csharp
// Instead of (MediaType[])Enum.GetValues(typeof(MediaType))
// or Enum.GetValues(typeof(MediaType)).Cast<MediaType>()
foreach (var mediaType in Enum.GetValues<MediaType>()) {
    // ...
}

string[] names = Enum.GetNames<MediaType>();
```

Both forward to the non-generic overloads rather than reproducing the runtime's implementation.
That version reads the values through an internal cache that stores them as the enum's
*underlying* type, so it has to dispatch on that type and clone the result before handing it
out. Neither problem exists at the public API: `Enum.GetValues(Type)` already returns an array
whose runtime type is `TEnum[]`, so the cast alone suffices, and `Enum.GetNames(Type)` already
returns a fresh array on every call.

These only help where the enum type is known at compile time. Reflection-driven code holding a
`Type` — walking properties to build a schema, say — still calls the non-generic overloads, and
should.

## Stopwatch and Stream

`StopwatchExtensions` adds the allocation-free timing pattern from modern .NET:
`Stopwatch.GetElapsedTime(startingTimestamp)` and
`Stopwatch.GetElapsedTime(startingTimestamp, endingTimestamp)` convert raw
`Stopwatch.GetTimestamp()` values into a `TimeSpan`, with no `Stopwatch` instance allocated:

```csharp
using System.Diagnostics;

var start = Stopwatch.GetTimestamp();
DoWork();
TimeSpan elapsed = Stopwatch.GetElapsedTime(start);
```

`StreamPolyfills` adds `stream.ReadExactly(Span<byte> buffer)`: it loops `Read` until the
buffer is completely filled and throws `EndOfStreamException` if the stream ends first —
unlike a bare `Read`, which may legally return fewer bytes than requested.

Finally, `StackTraceHiddenAttribute` itself is polyfilled as an internal type in
`System.Diagnostics`, which is what lets the throw helpers above carry the attribute at all.
Being internal, it only serves this package; consumers who want `[StackTraceHidden]` in their
own code need their own polyfill (or Unity's `[HideInCallstack]`, which Unity's console
honors).

## LINQ operators and span splitting

Two more files follow the same rule and are documented where they are used:

- `EnumerablePolyfills` (namespace `System.Linq`): `Index`, `DistinctBy` and `MaxBy`. They
  behave like the .NET methods of the same names: `Index` pairs each element with its position,
  `DistinctBy` keeps the first element for each key, and `MaxBy` returns the element with the
  largest key.
- `MemoryExtensionsPolyfills` (namespace `System`): `Split` and `SplitAny` over spans — see
  [Span extensions](../extensions/span-extensions.md).

> [!NOTE]
> A polyfill is a stand-in for a public API that a newer runtime already has. On a runtime that
> does have it, the stand-in and the real method are both in scope and a call to an extension
> method becomes ambiguous, so these files have to be compiled out there rather than left to go
> unused.

## See also

- [Unity paths](unity-paths.md) — the other startup-time infrastructure, captured automatically rather
  than through an API you call.
