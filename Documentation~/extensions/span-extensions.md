---
title: Span extensions
description: Split and SplitAny on ReadOnlySpan<T>, which give the position of each piece as a Range and do not allocate.
order: 3
tags: [extensions, spans]
sources:
  - Core/Polyfills/MemoryExtensionsPolyfills.cs
  - Core/Extensions/StringExtensions.cs
---

# Span extensions

`Split` and `SplitAny` divide a `ReadOnlySpan<T>` at each separator. They give the position of
each piece as a `Range` into the original span, so no substring or array is created. Use them
to parse text in code that runs often, where `string.Split` would allocate a string per piece.

The methods are in the `System` namespace, so they need no `using` line. They are
[polyfills](../utilities/polyfills.md) for the methods of the same names that .NET 9 added to
`MemoryExtensions`. The package compiles them only when `NET9_0_OR_GREATER` is not defined,
which is the case in Unity's .NET Standard 2.1 profile. On .NET 9 or later the same calls
resolve to the runtime's methods.

```csharp
using System;
using System.Globalization;

public static class InventoryParser {
    // "sword:1;potion:5;arrow:40"
    public static int CountItems(ReadOnlySpan<char> text) {
        var total = 0;
        foreach (var range in text.Split(';')) {
            var entry = text[range];
            var colon = entry.IndexOf(':');
            if (colon < 0) {
                continue;
            }

            total += int.Parse(entry[(colon + 1)..], NumberStyles.Integer, CultureInfo.InvariantCulture);
        }

        return total;
    }
}
```

To split a `string`, call `AsSpan()` on it first: `line.AsSpan().Split(';')`. Without it the
call resolves to `string.Split`.

## Methods

All three are extension methods on `ReadOnlySpan<T>` and need `T` to implement `IEquatable<T>`.

| Method | Description |
|---|---|
| `Split(T separator)` | Splits at each element equal to `separator` |
| `Split(ReadOnlySpan<T> separator)` | Splits at each occurrence of the whole `separator` sequence |
| `SplitAny(params ReadOnlySpan<T> separators)` | Splits at each element that is equal to any of `separators` |

`SplitAny` with no separators splits a span of `char` at each white-space character, as
`string.Split` does. For any other element type it gives the whole span as one piece.

```csharp
foreach (var range in text.Split("::")) { /* "a::b" gives "a" and "b" */ }
foreach (var range in text.SplitAny(';', ',')) { /* "a;b,c" gives "a", "b" and "c" */ }
```

## The enumerator

Each method returns a `SpanSplitEnumerator<T>`. Use it in a `foreach` loop, or call `MoveNext()`
and read `Current` yourself. `Current` is a `Range`. Index the span you split with it to get
the piece.

`SpanSplitEnumerator<T>` is a `ref struct`. It cannot be stored in a field, and it cannot be
kept across an `await` or a `yield return`. Finish the loop before the method awaits.

> [!NOTE]
> The type is nested in `MemoryExtensionsPolyfills` here and in `MemoryExtensions` on .NET 9.
> Declare it with `var` or use `foreach`, and the code compiles on both.

## Results

- Two separators in a row give an empty range between them. A separator at the start or the
  end gives an empty range before or after it. There is no option to skip empty pieces, so
  check `text[range].IsEmpty` if you need to.
- An empty span gives one empty range.
- A span with no separator in it gives one range that covers the whole span.
- `Split` with an empty separator sequence gives one range that covers the whole span.
- A `default` `SpanSplitEnumerator<T>` gives no ranges.

## See also

- [Polyfills](../utilities/polyfills.md): the other .NET methods the package provides where the
  runtime lacks them.
- [String extensions](string-extensions.md): `ToSlug` and `Indent`.
