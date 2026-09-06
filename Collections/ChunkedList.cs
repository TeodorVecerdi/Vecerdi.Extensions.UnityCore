using System.Collections;
using Unity.Scripting.LifecycleManagement;

namespace Vecerdi.Extensions.UnityCore.Collections;

/// <summary>
/// Allocation-free iterator over <see cref="ListSegment{T}"/> views of a source list. Construct one directly
/// and enumerate it with a <c>foreach</c>; the enumerator is a struct so no allocation occurs while iterating
/// the chunks.
/// </summary>
/// <remarks>
/// The yielded chunks are lightweight <see cref="ListSegment{T}"/> views over the original source, and
/// when the whole source already fits within a single chunk it is iterated in place. Because the chunks
/// reference the source directly, they must not outlive a single enumeration, and the source must not be
/// mutated while chunks are in use.
/// </remarks>
public readonly struct ChunkedList<T> {
    private readonly IReadOnlyList<T> m_Source;
    private readonly int m_ChunkSize;

    /// <summary>
    /// Creates a new <see cref="ChunkedList{T}"/> instance.
    /// </summary>
    /// <param name="source">The list to split into chunks.</param>
    /// <param name="chunkSize">The maximum number of elements per chunk. Must be greater than zero.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="source"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="chunkSize"/> is not positive.</exception>
    public ChunkedList(IReadOnlyList<T> source, int chunkSize) {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(chunkSize);
        m_Source = source;
        m_ChunkSize = chunkSize;
    }

    /// <summary>
    /// Returns an enumerator that iterates through the chunks of the list.
    /// </summary>
    /// <returns>An enumerator that iterates through the chunks of the list.</returns>
    public Enumerator GetEnumerator() => new(m_Source, m_ChunkSize);

    /// <summary>
    /// Returns the first chunk of the list.
    /// </summary>
    /// <returns>The first chunk of the list.</returns>
    public ListSegment<T> First() {
        var enumerator = GetEnumerator();
        enumerator.MoveNext();
        return enumerator.Current;
    }

    public struct Enumerator {
        private readonly IReadOnlyList<T> m_Source;
        private readonly int m_ChunkSize;
        private readonly int m_Count;
        private int m_Offset;
        private ListSegment<T> m_Current = ListSegment<T>.Empty;

        internal Enumerator(IReadOnlyList<T> source, int chunkSize) {
            m_Source = source;
            m_ChunkSize = chunkSize;
            m_Count = source.Count;
            m_Offset = 0;
            m_Current = ListSegment<T>.Empty;
        }

        public readonly ListSegment<T> Current => m_Current;

        public bool MoveNext() {
            if (m_Offset >= m_Count) {
                return false;
            }

            var count = Math.Min(m_ChunkSize, m_Count - m_Offset);
            m_Current = new ListSegment<T>(m_Source, m_Offset, count);
            m_Offset += count;
            return true;
        }
    }
}

/// <summary>
/// A contiguous view over a range of an <see cref="IReadOnlyList{T}"/>, the read-only-list analogue of
/// <see cref="ArraySegment{T}"/>. Because it references the underlying list directly it performs no copying,
/// but it must not outlive a mutation of that list.
/// </summary>
[NoAutoStaticsCleanup]
public readonly struct ListSegment<T> : IReadOnlyList<T> {
    public static readonly ListSegment<T> Empty = new([]);
    private readonly IReadOnlyList<T> m_Source;
    private readonly int m_Offset;
    private readonly int m_Count;

    public ListSegment(IReadOnlyList<T> source, int offset, int count) {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)offset + (uint)count, (uint)source.Count);
        m_Source = source;
        m_Offset = offset;
        m_Count = count;
    }

    public ListSegment(IReadOnlyList<T> source) {
        ArgumentNullException.ThrowIfNull(source);
        m_Source = source;
        m_Offset = 0;
        m_Count = source.Count;
    }

    public int Count => m_Count;
    public T this[int index] => m_Source[m_Offset + index];

    public Enumerator GetEnumerator() => new(m_Source, m_Offset, m_Count);
    IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public struct Enumerator : IEnumerator<T> {
        private readonly IReadOnlyList<T> m_Source;
        private readonly int m_Start;
        private readonly int m_End;
        private int m_Index;

        internal Enumerator(IReadOnlyList<T> source, int offset, int count) {
            m_Source = source;
            m_Start = offset;
            m_End = offset + count;
            m_Index = offset - 1;
        }

        public readonly T Current => m_Source[m_Index];
        readonly object? IEnumerator.Current => Current;

        public bool MoveNext() => ++m_Index < m_End;
        public void Reset() => m_Index = m_Start - 1;
        public readonly void Dispose() { }
    }
}
