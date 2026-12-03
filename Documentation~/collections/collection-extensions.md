---
title: Collection extensions
description: Extension methods for IReadOnlyList, IEnumerable and HashSet.
order: 3
tags: [collections, extensions]
sources:
  - Extensions/CollectionExtensions.cs
  - Core/Extensions/EnumerableExtensions.cs
  - Core/Extensions/HashSetExtensions.cs
---

# Collection extensions

These extension methods are in the `Vecerdi.Extensions.UnityCore.Extensions` namespace:

```csharp
using Vecerdi.Extensions.UnityCore.Extensions;
```

They throw `ArgumentNullException` when the collection they are called on is `null`. The one
exception is `AppendIfNotNull` with a `null` item, which returns the collection as it is.

## Lists

For any `IReadOnlyList<T>`:

| Method | Description |
|---|---|
| `GetValueOrDefault(int index)` | The element at `index`, or `default` if the index is negative or past the end |
| `IndexOf(T value, IEqualityComparer<T>? comparer = null)` | The index of the first element equal to `value`, or `-1`. Uses the default comparer for `T` if none is given |

```csharp
IReadOnlyList<string> names = GetTrackNames();

var selected = names.GetValueOrDefault(selectedIndex); // null if the index is out of range
var index = names.IndexOf("intro", StringComparer.OrdinalIgnoreCase);
```

These two are in the `Vecerdi.Extensions.UnityCore` assembly. The rest of this page is in
`Vecerdi.Extensions.Core`.

## Sequences

| Method | Description |
|---|---|
| `FirstOfType<T>()` | The first element that is a `T`. Throws `InvalidOperationException` if there is none |
| `FirstOfTypeOrDefault<T>()` | The first element that is a `T`, or `default` if there is none |
| `AppendIfNotNull(T? item)` | The sequence with `item` added at the end, or the sequence itself if `item` is `null` |
| `ForEach(Action<T> action)` | Calls `action` for each element |

`FirstOfType` and `FirstOfTypeOrDefault` take the non-generic `IEnumerable`, so they also work
on collections that are not typed, such as the children of a `Transform`:

```csharp
var firstChild = transform.FirstOfTypeOrDefault<Transform>();
```

`Index`, `DistinctBy` and `MaxBy` are not on this page. They are LINQ methods that newer
versions of .NET include, and the package provides them where the runtime does not. See
[polyfills](../utilities/polyfills.md).

## Hash sets

`AddRange(IEnumerable<T> items)` adds each element of `items` to a `HashSet<T>`. Elements that
are already in the set are skipped. It throws `ArgumentNullException` if `items` is `null`.

## See also

- [ChunkedList](chunked-list.md): going through a list in fixed-size chunks.
- [Async LINQ helpers](../async/async-linq.md): LINQ-style methods for sequences returned by a
  `UniTask`.
