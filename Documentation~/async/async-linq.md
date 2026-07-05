---
title: Awaited LINQ
description: Extensions that chain LINQ transforms and null checks directly onto UniTask-wrapped values and enumerables.
order: 3
tags: [async, extensions]
sources:
  - Extensions/AsyncExtensions.cs
  - Extensions/EnumerableAsyncExtensions.cs
---

# Awaited LINQ

Async code that fetches a collection and immediately transforms it normally needs an
intermediate local: await first, then `Where`, then `ToList`. The extensions in
`Vecerdi.Extensions.UnityCore.Extensions` remove that step by lifting the common LINQ operators
onto the *task* itself, so a fetch-filter-materialize pipeline reads as one expression:

```csharp
using Vecerdi.Extensions.UnityCore.Extensions;

m_Consumables = await InventoryService.GetItemsAsync(m_LoadedCharacter, cancellationToken)
    .WhereAsync(i => i.IsConsumable)
    .ToList();
```

Each operator awaits its source, applies the corresponding LINQ operator, and hands the result
back wrapped in a `UniTask` — nothing more. They add no scheduling, no cancellation, and no
laziness of their own; a `SelectAsync` with a synchronous selector is exactly as deferred as the
`Enumerable.Select` inside it, evaluated when the enumerable is finally consumed.

## The operators

`EnumerableAsyncExtensions` covers the operator-source combinations the codebase actually needed
rather than a full cross product. The verified surface:

| Operator | Source shapes | Notes |
|---|---|---|
| `ToList()` | `UniTask<IEnumerable<T>>`, `UniTask<IOrderedEnumerable<T>>`, `Task<IEnumerable<T>>` | The one operator with a `Task` overload |
| `ToHashSet()` | `UniTask<IEnumerable<T>>`, `UniTask<List<T>>` | |
| `SelectAsync(selector)` | `UniTask<IEnumerable<TSource>>`, `UniTask<List<TSource>>` | Synchronous `Func<TSource, TResult>` selector |
| `SelectAsync(asyncSelector)` | `UniTask<IEnumerable<TSource>>` | `Func<TSource, UniTask<TResult>>`; see below |
| `WhereAsync(predicate)` | `UniTask<IEnumerable<T>>`, `UniTask<List<T>>` | Synchronous predicate |
| `OrderByAsync(keySelector)` | `UniTask<IEnumerable<T>>`, `UniTask<List<T>>` | Key selector is `Func<T, IComparable>` |
| `OrderByDescendingAsync(keySelector)` | `UniTask<IEnumerable<T>>`, `UniTask<List<T>>` | Same key selector shape |
| `ToDictionaryAsync(keySelector)` | `UniTask<IEnumerable<TValue>>`, `UniTask<List<TValue>>` | |
| `ToDictionaryAsync(keySelector, elementSelector)` | `UniTask<IEnumerable<TSource>>`, `UniTask<List<TSource>>` | |

If the combination you want is missing — say `WhereAsync` on a `Task<List<T>>` — await it into a
local and use plain LINQ; the extensions are conveniences, not a framework.

`ToDictionaryAsync` is the workhorse in practice, indexing a fetched collection by id in one step
(this shape appears anywhere a repository or service fetch needs to become a lookup):

```csharp
var scoresByPlayerId = await LeaderboardService.ComputeScoresAsync(participants, cancellationToken)
    .ToDictionaryAsync(s => s.PlayerId);
```

The `OrderByAsync` pair returns `UniTask<IOrderedEnumerable<T>>`, which is why `ToList` has an
`IOrderedEnumerable` overload — the two chain:

```csharp
var saveSlots = await SaveSlotService.GetAllSlotsAsync(cancellationToken)
    .OrderByDescendingAsync(s => s.UpdatedAt)
    .ToList();
```

> [!NOTE]
> The ordering operators take `Func<T, IComparable>` rather than a generic key selector, so
> value-type keys (a `DateTimeOffset`, an `int`) are boxed once per element during the sort.
> Fine for UI-sized lists; for hot paths sort with `Enumerable.OrderBy` after awaiting.

## The async selector

The `SelectAsync` overload whose selector returns `UniTask<TResult>` behaves differently from
every other operator here: it starts the selector for every element and awaits them all —
UniTask's `WhenAll` shorthand — returning a fully materialized result in source order. The
projections run concurrently, not one at a time:

```csharp
// All DownloadThumbnailAsync calls run concurrently; results keep the input order.
var thumbnails = await GetInventoryItemsAsync(cancellationToken)
    .SelectAsync(item => DownloadThumbnailAsync(item, cancellationToken));
```

Use it deliberately: concurrent projection is exactly right for independent I/O, and exactly
wrong for work that must run sequentially or that hammers a resource per element.

## Null checks on UniTask results

`AsyncExtensions` handles the awkward seam where an API returns `UniTask<T?>` but the call site
knows — or must insist — that the value is present:

| Member | Description |
|---|---|
| `AsNonNull<T>()` | Reinterprets `UniTask<T?>` as `UniTask<T>` with no runtime check — an assertion to the compiler only |
| `ThrowIfNull<T>(string? message = null)` | Awaits and throws `InvalidOperationException` when the result is null |

`ThrowIfNull` is the safe default and is used liberally wherever a lookup is known to succeed by
construction:

```csharp
var equippedWeapon = await ItemDatabase.GetByIdAsync(id, cancellationToken).ThrowIfNull();
```

The default exception message names the expected type; pass a message when the caller has better
context. Reserve `AsNonNull` for spots where a check already happened and you only need the type
to say so — it will happily hand a null through if you're wrong.

## See also

- [AsyncHandler](async-handler.md) — cancellation for the async work these pipelines usually
  live inside.
