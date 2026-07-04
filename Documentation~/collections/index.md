---
title: Collections
description: Fixed-capacity and segmented collection types, plus helper extensions for lists, enumerables, and hash sets.
order: 0
tags: [index, collections]
---

# Collections

The collections area covers data structures the package ships alongside the extension methods
that make everyday collection work terser. [`CircularBuffer<T>`](circular-buffer.md) is a
fixed-capacity ring buffer for "the last N things" without per-item allocation.
[`ChunkedList<T>`](chunked-list.md) walks any `IReadOnlyList<T>` in fixed-size, allocation-free
windows, useful for batching work over a large list without carving out sublists.

The remaining extensions round out `IReadOnlyList<T>`, `IEnumerable<T>`, and `HashSet<T>` with
members the BCL is missing or that the codebase needs often enough to centralize: safe indexed
lookups, type-filtering, index-pairing, and the like. None of these allocate more than the
result they hand back.

## Articles

| Article | What it covers |
|---|---|
| [CircularBuffer](circular-buffer.md) | The fixed-capacity ring buffer: deque operations, bulk writes, zero-copy segment access |
| [ChunkedList](chunked-list.md) | Allocation-free chunked iteration over any `IReadOnlyList<T>`, and the `ListSegment<T>` view it yields |
| [Collection extensions](collection-extensions.md) | `IReadOnlyList<T>`, `IEnumerable<T>`, and `HashSet<T>` helper methods |

## Types at a glance

| Type | Documented in |
|---|---|
| `CircularBuffer<T>` | [CircularBuffer](circular-buffer.md) |
| `ChunkedList<T>`, `ListSegment<T>` | [ChunkedList](chunked-list.md) |
| `CollectionExtensions`, `EnumerableExtensions`, `HashSetExtensions` | [Collection extensions](collection-extensions.md) |
