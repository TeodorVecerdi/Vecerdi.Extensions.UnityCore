---
title: Span extensions
description: Zero-allocation span splitting — Split and SplitAny over ReadOnlySpan<T>, with a ref struct enumerator yielding Ranges.
order: 3
tags: [extensions, spans]
sources:
  - Core/Polyfills/MemoryExtensionsPolyfills.cs
---

# Span extensions

`MemoryExtensionsPolyfills` adds splitting to `ReadOnlySpan<T>`, mirroring the span-split API of
modern .NET, which Unity's runtime profile does not provide. It is declared in namespace
`System`, where the real methods live, so there is nothing to import — it is one of the
package's [polyfills](../utilities/polyfills.md). Splitting a span this way allocates nothing: no substrings, no arrays,
no iterator objects — just index arithmetic over the original memory. Reach for it in hot paths
that would otherwise call `string.Split`, such as per-frame parsing or processing large text.

Three entry points cover the usual separator shapes:

| Member | Description |
|---|---|
| `Split(T separator)` | Split on a single element |
| `Split(ReadOnlySpan<T> separator)` | Split on a multi-element sequence, treated as one separator |
| `SplitAny(params ReadOnlySpan<T> separators)` | Split wherever *any* of the given elements occurs |

All three require `T : IEquatable<T>` and return a `SpanSplitEnumerator<T>`, a `ref struct`
that is its own enumerator (`GetEnumerator()` returns `this`), so it composes directly with
`foreach`.

## Enumerating ranges

`Current` is a `System.Range`, not a span: the enumerator tells you *where* each piece is, and
you slice the original span yourself. That keeps the enumerator free of lifetime problems and
lets you index into the source however you like:

```csharp
ReadOnlySpan<char> line = "movie;2019;en".AsSpan();

foreach (var range in line.Split(';')) {
    var field = line[range];   // slice the source with the yielded Range
    Process(field);
}
```

`SplitAny` accepts its separators as a `params ReadOnlySpan<T>`, so
`line.SplitAny(' ', '\t', ';')` builds no array. The sequence overload matches the whole
separator as a unit — splitting `"a::b"` on `"::"` yields `a` and `b`.

## Edge behavior

The enumerator follows the BCL's span-split semantics:

- Adjacent separators yield empty ranges; there is no "remove empty entries" option. Filter with
  `if (!line[range].IsEmpty)` when you need it.
- An empty span yields exactly one empty range.
- An *empty sequence separator* never splits: the whole source is yielded as a single range.
- A `default`-constructed `SpanSplitEnumerator<T>` enumerates nothing.

Because `SpanSplitEnumerator<T>` is a `ref struct`, it lives on the stack and cannot cross an
`await` or `yield` boundary or be stored in a field. Do the splitting synchronously and pass the
resulting slices (or copies) onward.

## See also

- [String extensions](string-extensions.md) — `Indent` uses this splitter internally.
