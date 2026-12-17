---
title: ChunkedList
description: Going through a list in fixed-size chunks without copying its elements.
order: 2
tags: [collections]
sources:
  - Vecerdi.Extensions.Core/Collections/ChunkedList.cs
---

# ChunkedList

A `ChunkedList<T>` splits an `IReadOnlyList<T>` into chunks of a fixed size. Each chunk is a
[`ListSegment<T>`](#listsegment), a view of part of the list, so no elements are copied and no
new lists are created. Use it to process a large list in batches.

Both types are in the `Vecerdi.Extensions.UnityCore.Collections` namespace.

```csharp
using System.Collections.Generic;
using Vecerdi.Extensions.UnityCore.Collections;

IReadOnlyList<string> paths = GetAssetPaths();

foreach (var batch in new ChunkedList<string>(paths, chunkSize: 64)) {
    Import(batch); // a ListSegment<string> with up to 64 paths
}
```

The last chunk holds whatever is left. A list of 130 elements with a chunk size of 64 gives
chunks of 64, 64 and 2. An empty list gives no chunks.

The constructor throws `ArgumentNullException` if the list is `null` and
`ArgumentOutOfRangeException` if the chunk size is less than 1.

`ChunkedList<T>` works in a `foreach` but does not implement `IEnumerable<T>`, so LINQ methods
cannot be called on it. They can be called on each chunk. `First()` returns the first chunk, or
an empty segment if the list is empty.

Both `ChunkedList<T>` and its enumerator are structs, so the loop itself does not allocate.

## ListSegment

A `ListSegment<T>` is a range of an `IReadOnlyList<T>`, given by an offset and a count. It
implements `IReadOnlyList<T>` and reads its elements from the original list. It is the
counterpart of `ArraySegment<T>` for lists.

You can also create one directly:

```csharp
var middle = new ListSegment<int>(numbers, offset: 10, count: 5);
var all = new ListSegment<int>(numbers);
```

The constructor throws `ArgumentNullException` if the list is `null`, and
`ArgumentOutOfRangeException` if the offset or count is negative or the range goes past the end
of the list. `ListSegment<T>.Empty` is a segment with no elements.

Enumerating a `ListSegment<T>` variable with `foreach` does not allocate.

> [!WARNING]
> A segment does not copy the elements it covers. If the list changes after the segment is
> created, the segment shows the changed list, and it can go out of range if the list gets
> shorter. Copy the elements, for example with `ToArray()`, if you need them to stay the same.

## See also

- [CircularBuffer](circular-buffer.md): a fixed-capacity buffer that overwrites its oldest
  element.
- [Collection extensions](collection-extensions.md): helpers for lists, sequences and hash sets.
