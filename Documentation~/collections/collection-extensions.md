---
title: Collection extensions
description: Helper extension methods for IReadOnlyList, IEnumerable, and HashSet — safe lookups, type filtering, indexing, and key-based operators.
order: 3
tags: [collections, extensions]
sources:
  - Extensions/CollectionExtensions.cs
  - Core/Extensions/EnumerableExtensions.cs
  - Core/Extensions/HashSetExtensions.cs
  - Core/Polyfills/EnumerablePolyfills.cs
---

# Collection extensions

Three small static classes in `Vecerdi.Extensions.UnityCore.Extensions` fill gaps in the BCL's
collection surface: `CollectionExtensions` for indexed lookups on `IReadOnlyList<T>`,
`EnumerableExtensions` for sequence helpers, and `HashSetExtensions` for bulk insertion. All of
them are synchronous; the awaited-LINQ helpers over `UniTask` sequences live in the
[async area](../async/async-linq.md).

```csharp
using Vecerdi.Extensions.UnityCore.Extensions;
```

## Lists

`CollectionExtensions` adds two members to `IReadOnlyList<T>`:

| Member | Description |
|---|---|
| `GetValueOrDefault(int index)` | The element at `index`, or `default(T)` when the index is negative or past the end |
| `IndexOf(T value, IEqualityComparer<T>? comparer = null)` | Index of the first match by linear scan, or `-1`; uses `EqualityComparer<T>.Default` when no comparer is given |

`GetValueOrDefault` turns the "check the count, then index" dance into one call — handy when an
index arrives from user input or serialized data and out-of-range simply means "nothing there".
`IndexOf` brings `List<T>.IndexOf` to the read-only interface, with the comparer overload the
BCL version lacks:

```csharp
IReadOnlyList<string> names = GetTrackNames();

var selected = names.GetValueOrDefault(selectedIndex); // null instead of a throw
var index = names.IndexOf("intro", StringComparer.OrdinalIgnoreCase);
```

## Sequences

`EnumerableExtensions` covers filtering and a few sequence helpers; the indexing and key-based
operators that modern LINQ has (`Index`, `DistinctBy`, `MaxBy`) are in `EnumerablePolyfills`,
declared in namespace `System.Linq` so that `using System.Linq` brings them in with the rest. The two
type-filtering members work on the *non-generic* `IEnumerable`, which makes them a natural fit
for Unity's untyped collections (a `Transform`'s children, legacy `ArrayList`-shaped APIs):

| Member | Description |
|---|---|
| `FirstOfTypeOrDefault<T>()` | The first element that is a `T`, or `default(T)` when none is |
| `FirstOfType<T>()` | The first element that is a `T`; throws `InvalidOperationException` when none is |
| `Index()` | Pairs each element with its position as `(int Index, TSource Item)` tuples |
| `AppendIfNotNull(T? item)` | Appends `item` unless it is `null`, in which case the original sequence is returned unchanged |
| `ForEach(Action<T>)` | Eagerly invokes the action for every element |
| `DistinctBy(keySelector, comparer?)` | The first element per distinct key, in source order |
| `MaxBy(keySelector, comparer?)` | The element with the maximum key |

A few behaviors worth knowing beyond the table. `Index()` starts at zero and short-circuits to
an empty sequence for an empty array without creating an iterator. `AppendIfNotNull` with a
`null` item hands back the *same* sequence instance, so there is no wrapper cost on the skip
path. `DistinctBy` validates its arguments immediately — a `null` source or selector throws
`ArgumentNullException` at the call site, not on first iteration — and then streams lazily,
tracking seen keys in a `HashSet<TKey>`.

`Index`, `DistinctBy` and `MaxBy` mirror the modern BCL LINQ operators of the same names, which
Unity's runtime profile does not provide; the package backfills them with the same semantics,
as [polyfills](../utilities/polyfills.md). In
particular `MaxBy` keeps the BCL's null-key handling: when `TKey` is a reference type, elements
whose key is `null` are skipped, and if *every* key is `null` the first element is returned.
When the source itself is empty, `MaxBy` returns `default` for nullable `TSource` and throws
`InvalidOperationException` for non-nullable value types.

```csharp
var newestPerSeries = episodes
    .DistinctBy(e => e.SeriesId)
    .ToList();

var longest = episodes.MaxBy(e => e.Duration);
```

## Hash sets

`HashSetExtensions` adds `AddRange(IEnumerable<T>)` to `HashSet<T>`, inserting each element in
turn (duplicates are ignored, as with any `Add`). It is declared as a C# 14
`extension(HashSet<T>)` member rather than a classic `this`-parameter method — at the call site
that makes no difference, `set.AddRange(items)` works as you'd expect.

## See also

- [ChunkedList](chunked-list.md) — batching a large `IReadOnlyList<T>` without allocating
  sublists.
- [Async LINQ helpers](../async/async-linq.md) — `Select`/`Where`-style operators over
  `UniTask`-producing sequences.
- [Extensions area](../extensions/README.md) — the package's object, string, span, and Unity-type
  extensions.
