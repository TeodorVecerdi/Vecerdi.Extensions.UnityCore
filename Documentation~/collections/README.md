---
title: Collections
description: A fixed-capacity buffer, chunked iteration over lists, and extension methods for lists, sequences and hash sets.
order: 0
tags: [index, collections]
---

# Collections

This area has two collection types and a set of extension methods:

- [`CircularBuffer<T>`](circular-buffer.md) holds up to a fixed number of elements and overwrites
  the oldest one when it is full.
- [`ChunkedList<T>`](chunked-list.md) goes through a list in fixed-size chunks without copying
  its elements.
- The [collection extensions](collection-extensions.md) add a few methods to `IReadOnlyList<T>`,
  `IEnumerable<T>` and `HashSet<T>`.

## Articles

| Article | What it covers |
|---|---|
| [CircularBuffer](circular-buffer.md) | Adding and removing at both ends, what happens when the buffer is full, and reading its storage without copying |
| [ChunkedList](chunked-list.md) | Splitting a list into chunks, and the `ListSegment<T>` type each chunk is |
| [Collection extensions](collection-extensions.md) | Extension methods for `IReadOnlyList<T>`, `IEnumerable<T>` and `HashSet<T>` |

## Types at a glance

| Type | Documented in |
|---|---|
| `CircularBuffer<T>` | [CircularBuffer](circular-buffer.md) |
| `ChunkedList<T>`, `ListSegment<T>` | [ChunkedList](chunked-list.md) |
| `CollectionExtensions`, `EnumerableExtensions`, `HashSetExtensions` | [Collection extensions](collection-extensions.md) |
