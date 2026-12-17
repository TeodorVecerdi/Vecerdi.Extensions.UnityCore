---
title: CircularBuffer
description: A fixed-capacity buffer that overwrites its oldest element when full.
order: 1
tags: [collections]
sources:
  - Vecerdi.Extensions.Core/Collections/CircularBuffer.cs
---

# CircularBuffer

A `CircularBuffer<T>` holds up to a fixed number of elements. When it is full, adding an element
overwrites the one at the other end. Use it to keep the last N of something, such as recent frame
times or log lines, without allocating per element.

It is in the `Vecerdi.Extensions.UnityCore.Collections` namespace. It implements
`ICollection<T>` and `IReadOnlyCollection<T>`, so it works with LINQ.

```csharp
using System.Linq;
using UnityEngine;
using Vecerdi.Extensions.UnityCore.Collections;

public sealed class FrameTimeMeter : MonoBehaviour {
    private readonly CircularBuffer<float> m_FrameTimes = new(120);

    private void Update() {
        m_FrameTimes.PushBack(Time.unscaledDeltaTime); // drops the oldest sample once full
    }

    public float Average => m_FrameTimes.IsEmpty ? 0.0f : m_FrameTimes.Average();
}
```

The constructor takes the capacity, which has to be at least 1 and cannot change afterwards.

## Members

Elements can be added and removed at both ends. Index `0` is the front and `Count - 1` is the
back.

| Member | Description |
|---|---|
| `PushBack(T)`, `PushFront(T)` | Adds an element at that end. If the buffer is full, the element at the other end is overwritten |
| `PopBack()`, `PopFront()` | Removes and returns the element at that end. Throws `InvalidOperationException` if the buffer is empty |
| `Back()`, `Front()` | Returns the element at that end without removing it. Throws `InvalidOperationException` if the buffer is empty |
| `this[int]` | Gets or sets the element at an index. Throws `IndexOutOfRangeException` for an index outside `0` to `Count - 1` |
| `Count`, `Capacity` | The number of elements, and the most the buffer can hold |
| `IsEmpty`, `IsFull` | Whether `Count` is `0`, and whether it equals `Capacity` |
| `Contains(T)` | Whether an element equal to the argument is in the buffer |
| `Clear()` | Removes every element |
| `Add(T)` | The same as `PushBack(T)` |

`ICollection<T>.Remove` is not supported and throws `NotSupportedException`.

## Adding several elements

| Member | Description |
|---|---|
| `PushBack(T[])` | Adds the array's elements at the back, in order |
| `AddRange(IEnumerable<T>)` | Adds each element at the back, one at a time |

Both overwrite from the front when the buffer fills up. If the array passed to `PushBack` is
longer than the capacity, the buffer ends up holding the array's last `Capacity` elements.

## Reading the contents

| Member | Description |
|---|---|
| `foreach` | Enumerates front to back. Enumerating a `CircularBuffer<T>` variable does not allocate |
| `ToArray()` | A new array with the elements, front to back |
| `CopyTo(T[], int)` | Copies the elements into an existing array, starting at the given index |
| `GetSegments()` | The buffer's own storage, as one or two `Memory<T>` blocks |
| `AsSequence()` | The same storage as a `ReadOnlySequence<T>` |

`GetSegments` and `AsSequence` give access to the elements without copying them. The elements
are stored in an array that wraps around, so they form either one block or two. `Front` holds the
first elements and `Back` the rest, and `Back` is empty when there is only one block:

```csharp
var (front, back) = buffer.GetSegments();
Process(front.Span);
if (!back.IsEmpty) {
    Process(back.Span);
}
```

> [!WARNING]
> The segments, the sequence and the enumerator all read the buffer's storage directly. If you
> change the buffer while using one of them, nothing throws, and what they return no longer
> matches the buffer. Finish reading before you add or remove elements.

A `CircularBuffer<T>` is not safe to use from more than one thread at a time.

## See also

- [ChunkedList](chunked-list.md): going through a list in fixed-size chunks.
- [Collection extensions](collection-extensions.md): helpers for lists, sequences and hash sets.
