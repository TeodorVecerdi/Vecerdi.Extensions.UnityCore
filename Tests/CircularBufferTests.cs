using System;
using System.Buffers;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Vecerdi.Extensions.UnityCore.Collections;

namespace Vecerdi.Extensions.UnityCore.Tests;

[TestFixture]
public sealed class CircularBufferTests {
    [Test]
    public void Constructor_CreatesEmptyBuffer() {
        var buffer = new CircularBuffer<int>(5);

        Assert.That(buffer.Count, Is.EqualTo(0));
        Assert.That(buffer.Capacity, Is.EqualTo(5));
        Assert.That(buffer.IsEmpty, Is.True);
        Assert.That(buffer.IsFull, Is.False);
    }

    [Test]
    public void Constructor_WithZeroCapacity_ThrowsArgumentException() {
        Assert.Throws<ArgumentException>(() => _ = new CircularBuffer<int>(0));
    }

    [Test]
    public void Add_AddsElementToEmptyBuffer() {
        var buffer = new CircularBuffer<int>(3);
        buffer.Add(1);

        Assert.That(buffer.Count, Is.EqualTo(1));
        Assert.That(buffer.Front(), Is.EqualTo(1));
        Assert.That(buffer.Back(), Is.EqualTo(1));
    }

    [Test]
    public void PushBack_AddsElementToEmptyBuffer() {
        var buffer = new CircularBuffer<int>(3);
        buffer.PushBack(1);

        Assert.That(buffer.Count, Is.EqualTo(1));
        Assert.That(buffer.Front(), Is.EqualTo(1));
        Assert.That(buffer.Back(), Is.EqualTo(1));
    }

    [Test]
    public void PushFront_AddsElementToEmptyBuffer() {
        var buffer = new CircularBuffer<int>(3);
        buffer.PushFront(1);

        Assert.That(buffer.Count, Is.EqualTo(1));
        Assert.That(buffer.Front(), Is.EqualTo(1));
        Assert.That(buffer.Back(), Is.EqualTo(1));
    }

    [Test]
    public void PushBack_OverwritesOldestElementWhenFull() {
        var buffer = new CircularBuffer<int>(3);
        buffer.PushBack(1);
        buffer.PushBack(2);
        buffer.PushBack(3);
        buffer.PushBack(4);

        Assert.That(buffer.Count, Is.EqualTo(3));
        Assert.That(buffer.Front(), Is.EqualTo(2));
        Assert.That(buffer.Back(), Is.EqualTo(4));
    }

    [Test]
    public void PushFront_OverwritesNewestElementWhenFull() {
        var buffer = new CircularBuffer<int>(3);
        buffer.PushBack(1);
        buffer.PushBack(2);
        buffer.PushBack(3);
        buffer.PushFront(4);

        Assert.That(buffer.Count, Is.EqualTo(3));
        Assert.That(buffer.Front(), Is.EqualTo(4));
        Assert.That(buffer.Back(), Is.EqualTo(2));
    }

    [Test]
    public void PopBack_RemovesAndReturnsLastElement() {
        var buffer = new CircularBuffer<int>(3);
        buffer.PushBack(1);
        buffer.PushBack(2);

        var popped = buffer.PopBack();

        Assert.That(popped, Is.EqualTo(2));
        Assert.That(buffer.Count, Is.EqualTo(1));
        Assert.That(buffer.Front(), Is.EqualTo(1));
        Assert.That(buffer.Back(), Is.EqualTo(1));
    }

    [Test]
    public void PopFront_RemovesAndReturnsFirstElement() {
        var buffer = new CircularBuffer<int>(3);
        buffer.PushBack(1);
        buffer.PushBack(2);

        var popped = buffer.PopFront();

        Assert.That(popped, Is.EqualTo(1));
        Assert.That(buffer.Count, Is.EqualTo(1));
        Assert.That(buffer.Front(), Is.EqualTo(2));
        Assert.That(buffer.Back(), Is.EqualTo(2));
    }

    [Test]
    public void PopBack_OnEmptyBuffer_ThrowsInvalidOperationException() {
        var buffer = new CircularBuffer<int>(3);

        Assert.Throws<InvalidOperationException>(() => buffer.PopBack());
    }

    [Test]
    public void PopFront_OnEmptyBuffer_ThrowsInvalidOperationException() {
        var buffer = new CircularBuffer<int>(3);

        Assert.Throws<InvalidOperationException>(() => buffer.PopFront());
    }

    [Test]
    public void Indexer_GetAndSet_WorksCorrectly() {
        var buffer = new CircularBuffer<int>(3);
        buffer.PushBack(1);
        buffer.PushBack(2);
        buffer.PushBack(3);

        Assert.That(buffer[0], Is.EqualTo(1));
        Assert.That(buffer[1], Is.EqualTo(2));
        Assert.That(buffer[2], Is.EqualTo(3));

        buffer[1] = 4;

        Assert.That(buffer[1], Is.EqualTo(4));
    }

    [Test]
    public void Indexer_OutOfRange_ThrowsIndexOutOfRangeException() {
        var buffer = new CircularBuffer<int>(3);
        buffer.PushBack(1);

        Assert.Throws<IndexOutOfRangeException>(() => _ = buffer[-1]);
        Assert.Throws<IndexOutOfRangeException>(() => _ = buffer[1]);
        Assert.Throws<IndexOutOfRangeException>(() => buffer[-1] = 0);
        Assert.Throws<IndexOutOfRangeException>(() => buffer[1] = 0);
    }

    [Test]
    public void Contains_ReturnsTrueForExistingElement() {
        var buffer = new CircularBuffer<int>(3);
        buffer.PushBack(1);
        buffer.PushBack(2);

        Assert.That(buffer.Contains(1), Is.True);
        Assert.That(buffer.Contains(2), Is.True);
    }

    [Test]
    public void Contains_ReturnsFalseForNonExistingElement() {
        var buffer = new CircularBuffer<int>(3);
        buffer.PushBack(1);
        buffer.PushBack(2);

        Assert.That(buffer.Contains(3), Is.False);
    }

    [Test]
    public void Contains_WithNull_ReturnsTrue() {
        var buffer = new CircularBuffer<string?>(3);
        buffer.PushBack("one");
        buffer.PushBack((string?)null);
        buffer.PushBack("three");

        Assert.That(buffer.Contains("one"), Is.True);
        Assert.That(buffer.Contains(null), Is.True);
        Assert.That(buffer.Contains("two"), Is.False);
    }

    [Test]
    public void Contains_WithNullableType_WorksCorrectly() {
        var buffer = new CircularBuffer<int?>(3);
        buffer.PushBack(1);
        buffer.PushBack((int?)null);
        buffer.PushBack(3);

        Assert.That(buffer.Contains(1), Is.True);
        Assert.That(buffer.Contains(null), Is.True);
        Assert.That(buffer.Contains(2), Is.False);
    }

    [Test]
    public void Contains_WithValueType_WorksCorrectly() {
        var buffer = new CircularBuffer<int>(3);
        buffer.PushBack(1);
        buffer.PushBack(2);
        buffer.PushBack(3);

        Assert.That(buffer.Contains(2), Is.True);
        Assert.That(buffer.Contains(4), Is.False);
    }

    [Test]
    public void Contains_WithCustomType_WorksCorrectly() {
        var buffer = new CircularBuffer<CustomClass>(3);
        var obj1 = new CustomClass(1);
        var obj2 = new CustomClass(2);
        var obj3 = new CustomClass(3);

        buffer.PushBack(obj1);
        buffer.PushBack(obj2);
        buffer.PushBack(obj3);

        Assert.That(buffer.Contains(obj2), Is.True);
        Assert.That(buffer.Contains(new CustomClass(2)), Is.True);
        Assert.That(buffer.Contains(new CustomClass(4)), Is.False);
    }

    [Test]
    public void Clear_EmptiesTheBuffer() {
        var buffer = new CircularBuffer<int>(3);
        buffer.PushBack(1);
        buffer.PushBack(2);

        buffer.Clear();

        Assert.That(buffer.Count, Is.EqualTo(0));
        Assert.That(buffer.IsEmpty, Is.True);
    }

    [Test]
    public void Clear_WithWrappedBuffer_ReleasesAllReferences() {
        var buffer = new CircularBuffer<object>(4);
        // PushFront places the element at the far end of the backing array (wrapped range).
        buffer.PushFront(new object());
        buffer.PushBack(new object());

        buffer.Clear();

        var backingArray = (object?[])typeof(CircularBuffer<object>)
            .GetField("m_Buffer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .GetValue(buffer)!;
        Assert.That(backingArray, Is.All.Null);
    }

    [Test]
    public void Clear_AfterPop_ReleasesVacatedSlotReferences() {
        var buffer = new CircularBuffer<object>(4);
        buffer.PushBack(new object());
        buffer.PushBack(new object());
        buffer.PopBack();

        buffer.Clear();

        var backingArray = (object?[])typeof(CircularBuffer<object>)
            .GetField("m_Buffer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .GetValue(buffer)!;
        Assert.That(backingArray, Is.All.Null);
    }

    [Test]
    public void ToArray_ReturnsCorrectArray() {
        var buffer = new CircularBuffer<int>(3);
        buffer.PushBack(1);
        buffer.PushBack(2);
        buffer.PushBack(3);

        var array = buffer.ToArray();

        Assert.That(array, Is.EqualTo(new[] { 1, 2, 3 }));
    }

    [Test]
    public void CopyTo_CopiesElementsCorrectly() {
        var buffer = new CircularBuffer<int>(3);
        buffer.PushBack(1);
        buffer.PushBack(2);
        buffer.PushBack(3);

        var array = new int[5];
        buffer.CopyTo(array, 1);

        Assert.That(array, Is.EqualTo(new[] { 0, 1, 2, 3, 0 }));
    }

    [Test]
    public void GetEnumerator_EnumeratesCorrectly() {
        var buffer = new CircularBuffer<int>(3);
        buffer.PushBack(1);
        buffer.PushBack(2);
        buffer.PushBack(3);

        var list = buffer.ToList();

        Assert.That(list, Is.EqualTo(new[] { 1, 2, 3 }));
    }

    [Test]
    public void AddRange_AddsElementsCorrectly() {
        var buffer = new CircularBuffer<int>(5);
        buffer.AddRange(new[] { 1, 2, 3, 4, 5, 6 });

        Assert.That(buffer.Count, Is.EqualTo(5));
        Assert.That(buffer.ToArray(), Is.EqualTo(new[] { 2, 3, 4, 5, 6 }));
    }

    [Test]
    public void Constructor_WithCapacityOne_WorksCorrectly() {
        var buffer = new CircularBuffer<int>(1);
        buffer.PushBack(1);

        Assert.That(buffer.Count, Is.EqualTo(1));
        Assert.That(buffer.IsFull, Is.True);

        buffer.PushBack(2);

        Assert.That(buffer.Count, Is.EqualTo(1));
        Assert.That(buffer[0], Is.EqualTo(2));
    }

    [Test]
    public void PushBack_Array_AddsElementsCorrectly() {
        var buffer = new CircularBuffer<int>(5);
        buffer.PushBack([1, 2, 3]);

        Assert.That(buffer.Count, Is.EqualTo(3));
        Assert.That(buffer.ToArray(), Is.EqualTo(new[] { 1, 2, 3 }));

        buffer.PushBack([4, 5, 6, 7]);

        Assert.That(buffer.Count, Is.EqualTo(5));
        Assert.That(buffer.ToArray(), Is.EqualTo(new[] { 3, 4, 5, 6, 7 }));
    }

    [Test]
    public void PushBack_Array_WrapsCorrectly() {
        var buffer = new CircularBuffer<int>(5);
        buffer.PushBack([1, 2, 3]);

        Assert.That(buffer.ToArray(), Is.EqualTo(new[] { 1, 2, 3 }));

        buffer.PushBack([4, 5, 6, 7]);

        Assert.That(buffer.ToArray(), Is.EqualTo(new[] { 3, 4, 5, 6, 7 }));
    }

    [Test]
    public void PushBack_Array_LargerThanCapacity() {
        var buffer = new CircularBuffer<int>(5);
        buffer.PushBack([1, 2, 3, 4, 5, 6, 7, 8]);

        Assert.That(buffer.ToArray(), Is.EqualTo(new[] { 4, 5, 6, 7, 8 }));
    }

    [Test]
    public void PushBack_WithNullArray_ThrowsArgumentNullException() {
        var buffer = new CircularBuffer<int>(5);

        Assert.Throws<ArgumentNullException>(() => buffer.PushBack(null!));
    }

    [Test]
    public void GetSegments_ReturnsCorrectSegments() {
        var buffer = new CircularBuffer<int>(5);
        buffer.PushBack([1, 2, 3, 4, 5]);
        buffer.PopFront();
        buffer.PopFront();
        buffer.PushBack(6);
        buffer.PushBack(7);

        var (front, back) = buffer.GetSegments();

        Assert.That(front.ToArray(), Is.EqualTo(new[] { 3, 4, 5 }));
        Assert.That(back.ToArray(), Is.EqualTo(new[] { 6, 7 }));
    }

    [Test]
    public void CircularBuffer_WithReferenceType_HandlesNullValues() {
        var buffer = new CircularBuffer<string?>(3);
        buffer.PushBack("one");
        buffer.PushBack((string?)null);
        buffer.PushBack("three");

        Assert.That(buffer.Contains(null), Is.True);
        Assert.That(buffer[1], Is.Null);
    }

    [Test]
    public void Enumerator_Reset_ResetsToBeginning() {
        var buffer = new CircularBuffer<int>(3);
        buffer.PushBack([1, 2, 3]);

        using var enumerator = buffer.GetEnumerator();
        enumerator.MoveNext();
        enumerator.MoveNext();
        enumerator.Reset();

        Assert.That(enumerator.MoveNext(), Is.True);
        Assert.That(enumerator.Current, Is.EqualTo(1));
    }

    [Test]
    public void FrontAndBack_OnWrappedBuffer_ReturnsCorrectElements() {
        var buffer = new CircularBuffer<int>(3);
        buffer.PushBack(1);
        buffer.PushBack(2);
        buffer.PushBack(3);
        buffer.PushBack(4);

        Assert.That(buffer.Front(), Is.EqualTo(2));
        Assert.That(buffer.Back(), Is.EqualTo(4));
    }

    [Test]
    public void Indexer_OnWrappedBuffer_AccessesCorrectElements() {
        var buffer = new CircularBuffer<int>(3);
        buffer.PushBack(1);
        buffer.PushBack(2);
        buffer.PushBack(3);
        buffer.PushBack(4);

        Assert.That(buffer[0], Is.EqualTo(2));
        Assert.That(buffer[1], Is.EqualTo(3));
        Assert.That(buffer[2], Is.EqualTo(4));
    }

    [Test]
    public void ToArray_OnWrappedBuffer_ReturnsCorrectArray() {
        var buffer = new CircularBuffer<int>(3);
        buffer.PushBack(1);
        buffer.PushBack(2);
        buffer.PushBack(3);
        buffer.PushBack(4);

        var array = buffer.ToArray();

        Assert.That(array, Is.EqualTo(new[] { 2, 3, 4 }));
    }

    [Test]
    public void CopyTo_WithInsufficientSpace_ThrowsArgumentException() {
        var buffer = new CircularBuffer<int>(3);
        buffer.PushBack([1, 2, 3]);

        var smallArray = new int[2];

        Assert.Throws<ArgumentException>(() => buffer.CopyTo(smallArray, 0));
    }

    [Test]
    public void CopyTo_WithNullArray_ThrowsArgumentNullException() {
        var buffer = new CircularBuffer<int>(3);
        buffer.PushBack([1, 2, 3]);

        Assert.Throws<ArgumentNullException>(() => buffer.CopyTo(null!, 0));
    }

    [Test]
    public void CopyTo_WithNegativeArrayIndex_ThrowsArgumentOutOfRangeException() {
        var buffer = new CircularBuffer<int>(3);
        buffer.PushBack([1, 2, 3]);

        var array = new int[3];

        Assert.Throws<ArgumentOutOfRangeException>(() => buffer.CopyTo(array, -1));
    }

    [Test]
    public void AddRange_WithNullCollection_ThrowsArgumentNullException() {
        var buffer = new CircularBuffer<int>(3);

        Assert.Throws<ArgumentNullException>(() => buffer.AddRange(null!));
    }

    [Test]
    public void IsReadOnly_ReturnsFalse() {
        var buffer = new CircularBuffer<int>(3);

        Assert.That(buffer.IsReadOnly, Is.False);
    }

    [Test]
    public void ICollection_Remove_ThrowsUnsupportedException() {
        var buffer = new CircularBuffer<int>(3);

        Assert.Throws<NotSupportedException>(() => ((ICollection<int>)buffer).Remove(1));
    }

    [Test]
    public void IEnumerable_GetEnumerator_CorrectlyEnumerates() {
        var buffer = new CircularBuffer<int>(3);
        buffer.PushBack([1, 2, 3]);

        IEnumerable<int> enumerable = buffer;
        var list = enumerable.ToList();

        Assert.That(list, Is.EqualTo(new[] { 1, 2, 3 }));
    }

    [Test]
    public void AsSequence_WhenBufferIsEmpty_ReturnsEmptySequence() {
        var buffer = new CircularBuffer<int>(4);

        var sequence = buffer.AsSequence();

        Assert.That(sequence.Length, Is.EqualTo(0));
        Assert.That(sequence.ToArray(), Is.Empty);
    }

    [Test]
    public void AsSequence_WhenBufferIsContiguous_ReturnsSingleSegmentInBufferOrder() {
        var buffer = new CircularBuffer<int>(5);
        buffer.PushBack([1, 2, 3]);

        var sequence = buffer.AsSequence();

        Assert.That(sequence.IsSingleSegment, Is.True);
        Assert.That(sequence.ToArray(), Is.EqualTo(new[] { 1, 2, 3 }));
    }

    [Test]
    public void AsSequence_WhenBufferWraps_ReturnsTwoSegmentsInBufferOrder() {
        var buffer = CreateWrappedBuffer();

        var sequence = buffer.AsSequence();

        Assert.That(sequence.IsSingleSegment, Is.False);
        Assert.That(sequence.ToArray(), Is.EqualTo(new[] { 2, 3, 4, 5, 6 }));
    }

    [Test]
    public void AsSequence_SliceFromTail_ReturnsMostRecentItemsAcrossWrapBoundary() {
        var buffer = CreateWrappedBuffer();

        var recentItems = buffer.AsSequence().Slice(buffer.Count - 3).ToArray();

        Assert.That(recentItems, Is.EqualTo(new[] { 4, 5, 6 }));
    }

    private static CircularBuffer<int> CreateWrappedBuffer() {
        var buffer = new CircularBuffer<int>(5);
        buffer.PushBack(1);
        buffer.PushBack(2);
        buffer.PushBack(3);
        buffer.PushBack(4);
        buffer.PushBack(5);
        buffer.PushBack(6);
        return buffer;
    }

    private sealed class CustomClass(int value) {
        public int Value { get; } = value;

        public override bool Equals(object? obj) => obj is CustomClass other && Value == other.Value;

        public override int GetHashCode() => Value.GetHashCode();
    }
}
