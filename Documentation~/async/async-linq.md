---
title: Async LINQ helpers
description: LINQ-style extension methods for a sequence returned by a UniTask or Task, and null checks for a UniTask result.
order: 3
tags: [async, extensions]
sources:
  - Extensions/AsyncExtensions.cs
  - Extensions/EnumerableAsyncExtensions.cs
---

# Async LINQ helpers

These extension methods apply a LINQ method to a sequence that a task returns. Each one awaits
the task and calls the LINQ method of the same name on the result, so a call that fetches a
sequence and then filters, sorts or converts it can be written as one expression.

They are in the `Vecerdi.Extensions.UnityCore.Extensions` namespace, in the
`Vecerdi.Extensions.UnityCore` assembly.

```csharp
using Vecerdi.Extensions.UnityCore.Extensions;

// GetItemsAsync returns UniTask<IEnumerable<Item>>.
List<Item> consumables = await inventory.GetItemsAsync(cancellationToken)
    .WhereAsync(item => item.IsConsumable)
    .OrderByAsync(item => item.Name)
    .ToList();
```

## Methods

Every method returns a `UniTask`, including the ones that are called on a `Task`.

| Method | Called on | Result |
|---|---|---|
| `ToList()` | `UniTask<IEnumerable<T>>`, `UniTask<IOrderedEnumerable<T>>`, `Task<IEnumerable<T>>` | `List<T>` |
| `ToHashSet()` | `UniTask<IEnumerable<T>>`, `UniTask<List<T>>` | `HashSet<T>` |
| `WhereAsync(predicate)` | `UniTask<IEnumerable<T>>`, `UniTask<List<T>>` | `IEnumerable<T>` |
| `SelectAsync(selector)` | `UniTask<IEnumerable<T>>`, `UniTask<List<T>>` | `IEnumerable<TResult>` |
| `SelectAsync(asyncSelector)` | `UniTask<IEnumerable<T>>` | `IEnumerable<TResult>` |
| `OrderByAsync(keySelector)` | `UniTask<IEnumerable<T>>`, `UniTask<List<T>>` | `IOrderedEnumerable<T>` |
| `OrderByDescendingAsync(keySelector)` | `UniTask<IEnumerable<T>>`, `UniTask<List<T>>` | `IOrderedEnumerable<T>` |
| `ToDictionaryAsync(keySelector)` | `UniTask<IEnumerable<T>>`, `UniTask<List<T>>`, `Task<IEnumerable<T>>`, `Task<List<T>>` | `Dictionary<TKey, T>` |
| `ToDictionaryAsync(keySelector, elementSelector)` | `UniTask<IEnumerable<T>>`, `UniTask<List<T>>`, `Task<IEnumerable<T>>`, `Task<List<T>>` | `Dictionary<TKey, TValue>` |

Points to check before you chain:

- **Names.** `ToList` and `ToHashSet` have no `Async` suffix. The other methods have one.
- **Exact source type.** The task's type has to be one of the listed types exactly. A
  `UniTask<Item[]>` or a `UniTask<IReadOnlyList<Item>>` does not match. For those, await the task
  and use LINQ on the result.
- **`Task` sources.** Only `ToList` and `ToDictionaryAsync` accept a `Task`.
- **After ordering.** `OrderByAsync` and `OrderByDescendingAsync` return a
  `UniTask<IOrderedEnumerable<T>>`. Only `ToList` accepts that type.
- **After `ToList`.** A `UniTask<List<T>>` is accepted by every method except `ToList` and the
  `SelectAsync` overload with an async selector.

`WhereAsync`, `OrderByAsync`, `OrderByDescendingAsync` and `SelectAsync` with a synchronous
selector return the lazy sequence that LINQ returns. The predicate or selector runs when the
sequence is enumerated, for example by the `ToList` at the end of the chain.

The methods throw what the LINQ method throws. `ToDictionaryAsync` throws `ArgumentException`
when two elements have the same key.

## SelectAsync with an async selector

One `SelectAsync` overload takes a selector that returns a `UniTask<TResult>`. It calls the
selector for every element, awaits all the returned tasks together, and returns the results in
the order of the source. The selector's tasks run concurrently.

```csharp
// GetItemsAsync returns UniTask<IEnumerable<Item>>.
IEnumerable<Sprite> icons = await inventory.GetItemsAsync(cancellationToken)
    .SelectAsync(item => LoadIconAsync(item, cancellationToken));
```

Use it when the operations are independent. If they have to run one after another, await the
sequence and loop over it.

> [!WARNING]
> This overload exists only for `UniTask<IEnumerable<T>>`. On a `UniTask<List<T>>`, the same call
> compiles against the synchronous overload and returns an `IEnumerable<UniTask<TResult>>`: the
> tasks are not awaited, and each one starts only when the sequence is enumerated.

## Null checks

`AsyncExtensions` has two methods for a `UniTask<T?>` whose result should not be `null`. They are
for nullable reference types.

| Method | Description |
|---|---|
| `ThrowIfNull(string? message = null)` | Awaits the task and returns the result as a `T`. Throws `InvalidOperationException` if the result is `null` |
| `AsNonNull()` | Returns the same task typed as `UniTask<T>`. Makes no check |

```csharp
// FindItemAsync returns UniTask<Item?>.
Item sword = await inventory.FindItemAsync("sword", cancellationToken)
    .ThrowIfNull("The starting inventory has no sword.");
```

Without a `message`, the exception message names the type `T`.

`AsNonNull` only changes the type that the compiler sees. If the result is `null` after all, the
caller receives `null` in a variable typed as non-nullable. Use it when the result has already
been checked or cannot be `null`, and `ThrowIfNull` otherwise.

## See also

- [Collection extensions](../collections/collection-extensions.md): extension methods for
  sequences and lists that are not wrapped in a task.
- [AsyncHandler](async-handler.md): cancelling the previous run of an async operation.
