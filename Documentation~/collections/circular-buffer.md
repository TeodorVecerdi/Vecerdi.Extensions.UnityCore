---
title: CircularBuffer
description: A fixed-capacity ring buffer with deque operations, overwrite-on-full semantics, and zero-copy segment access.
order: 1
tags: [collections]
sources:
  - Core/Collections/CircularBuffer.cs
---

# CircularBuffer

`CircularBuffer<T>` is a fixed-capacity ring buffer: it allocates its storage once, supports
push and pop at both ends, and when full silently overwrites the oldest element instead of
growing. Reach for it wherever you want "the last N things" without per-item allocation —
rolling logs, frame-time histories, recent-input queues. It lives in
`Vecerdi.Extensions.UnityCore.Collections` and implements `ICollection<T>` and
`IReadOnlyCollection<T>`, so it drops into LINQ and collection-taking APIs.

```csharp
using Vecerdi.Extensions.UnityCore.Collections;

var frameTimes = new CircularBuffer<float>(120);

void Update() {
    frameTimes.PushBack(Time.unscaledDeltaTime); // oldest sample falls out once full
}

float Average() => frameTimes.IsEmpty ? 0f : frameTimes.Average();
```

## Deque operations

The buffer is a double-ended queue over a ring. Index `0` is always the front (oldest element
under pure `PushBack` use), `Count - 1` the back:

| Member | Description |
|---|---|
| `PushBack(T)` / `PushFront(T)` | Add at an end; when full, overwrites the element at the opposite end |
| `PopBack()` / `PopFront()` | Remove and return an end element; throws `InvalidOperationException` when empty |
| `Front()` / `Back()` | Peek at an end without removing; throws when empty |
| `this[int]` | Random access by logical index, get and set; range-checked |
| `Count` / `Capacity` | Current element count and the fixed storage size |
| `IsEmpty` / `IsFull` | Convenience state checks |
| `Clear()` | Resets to empty in O(1) |

`Add` is an alias for `PushBack`, which is what makes the class a well-behaved `ICollection<T>`;
`Remove` is the one interface member that is not supported and throws `NotSupportedException` —
a ring buffer has no efficient arbitrary removal.

`Clear` only resets the internal pointers: stored elements are not overwritten, so for
reference types the buffer keeps the old objects alive until new pushes replace them.

## Bulk writes

`PushBack(T[] items)` copies a whole array in at most two `Array.Copy` calls, with the same
overwrite semantics applied in bulk: if the array is larger than the capacity, only its last
`Capacity` elements end up in the buffer. `AddRange(IEnumerable<T>)` is the convenience form
for arbitrary sequences and pushes one element at a time.

## Reading without copying

Because the storage is a ring, the live contents occupy one or two contiguous runs of the
underlying array. `GetSegments()` exposes them directly as
`(Memory<T> Front, Memory<T> Back)` — front-to-back order, zero copies — and `AsSequence()`
wraps the same runs in a `ReadOnlySequence<T>` for APIs that consume sequences:

```csharp
var (front, back) = buffer.GetSegments();
ProcessSpan(front.Span);
if (!back.IsEmpty) {
    ProcessSpan(back.Span);
}
```

When you do want a copy, `ToArray()` returns the contents as a fresh front-to-back array and
`CopyTo(T[], int)` fills a caller-provided one.

Enumeration uses a custom struct enumerator, so a `foreach` over a `CircularBuffer<T>`-typed
variable does not allocate.

> [!WARNING]
> The segments, the sequence, and the enumerator are all views over the live storage, captured
> at the moment you ask for them. There is no version check: pushing while one is in use does
> not throw, it silently changes (or stops matching) what the view sees. Finish reading before
> mutating, and treat the buffer as single-threaded — nothing here is synchronized.

## See also

- [ChunkedList](chunked-list.md) — allocation-free chunked iteration over an existing list.
- [Collection extensions](collection-extensions.md) — helpers for `IReadOnlyList<T>`,
  `IEnumerable<T>`, and `HashSet<T>`.
