---
title: ChunkedList
description: Allocation-free chunked iteration over any IReadOnlyList<T>, yielding lightweight ListSegment<T> windows.
order: 2
tags: [collections]
sources:
  - Core/Collections/ChunkedList.cs
---

# ChunkedList

`ChunkedList<T>` walks an existing `IReadOnlyList<T>` in fixed-size windows without copying any
elements or allocating a new list per chunk. Construct one over a source and a chunk size,
`foreach` it, and each iteration hands you a [`ListSegment<T>`](#the-listsegment-view) — a view over that
slice of the original list. Reach for it when you need to batch work over a large list (uploading
in pages, processing a big result set in bounded groups) without slicing sublists for every
batch. It lives in `Vecerdi.Extensions.UnityCore.Collections`.

```csharp
using Vecerdi.Extensions.UnityCore.Collections;

IReadOnlyList<string> paths = GetAllAssetPaths(); // could be thousands of entries

foreach (var batch in new ChunkedList<string>(paths, chunkSize: 64)) {
    await ImportBatchAsync(batch); // batch is a ListSegment<string> of up to 64 paths
}
```

`ChunkedList<T>` is a readonly struct with a matching struct `Enumerator`, so the `foreach` above
allocates nothing beyond whatever `ImportBatchAsync` itself needs. The last chunk is simply
whatever remains — if `paths` has 130 entries and the chunk size is 64, you get two chunks of 64
followed by one of 2. The constructor validates eagerly: it throws `ArgumentNullException` when
`source` is `null` and `ArgumentOutOfRangeException` when `chunkSize` is not greater than zero.

> [!WARNING]
> The yielded `ListSegment<T>` values reference the source list directly — they must not outlive
> a single enumeration, and the source must not be mutated while chunks from it are still in use.
> Both constraints follow the same rule as [`CircularBuffer<T>`](circular-buffer.md)'s segment
> views: finish using a chunk (or copy it) before advancing the enumerator or changing the source.

`ChunkedList<T>` only exposes a duck-typed `GetEnumerator()` — it does not implement
`IEnumerable<T>` — so it works in a `foreach` but not directly as a LINQ source. The chunks
themselves do: `ListSegment<T>` implements `IReadOnlyList<T>`, so LINQ over an individual chunk
works as usual.

## The ListSegment view

`ListSegment<T>` is the read-only-list analogue of `ArraySegment<T>`: a contiguous
`(offset, count)` window over an `IReadOnlyList<T>` that implements `IReadOnlyList<T>` itself and
indexes straight into the source, with no copying. You can construct one directly instead of
going through `ChunkedList<T>`, for example to hand a caller a slice of a list you already have:

```csharp
var segment = new ListSegment<int>(source, offset: 10, count: 5);
```

The constructor is range-checked: it throws `ArgumentNullException` for a `null` source, and
`ArgumentOutOfRangeException` when `offset` or `count` is negative or when `offset + count`
exceeds the source's `Count`. `Count` and the indexer (`this[int]`) read through to the
underlying source at `offset + index`; enumeration uses its own struct enumerator, so a
`foreach` over a `ListSegment<T>` — including the ones a `ChunkedList<T>` hands you — does not
allocate either. Like the chunks above, a `ListSegment<T>` is only valid as long as the
underlying list isn't mutated out from under it.

## See also

- [CircularBuffer](circular-buffer.md) — the package's other zero-copy collection view, with the
  same "don't outlive a mutation" caveat on its segments.
- [Collection extensions](collection-extensions.md) — helpers for `IReadOnlyList<T>` and
  `IEnumerable<T>` that pair well with chunked processing.
