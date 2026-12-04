using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Vecerdi.Extensions.UnityCore.Collections;

namespace Vecerdi.Extensions.UnityCore.Tests;

[TestFixture]
public sealed class ChunkedListTests {
    [Test]
    public void Chunks_CoverTheSourceInOrder_WithAShorterLastChunk() {
        var chunks = Chunks(Enumerable.Range(1, 7).ToList(), chunkSize: 3);

        Assert.That(chunks, Is.EqualTo(new[] { new[] { 1, 2, 3 }, new[] { 4, 5, 6 }, new[] { 7 } }));
    }

    [Test]
    public void Chunks_OfASourceThatDividesEvenly_AreAllFull() {
        var chunks = Chunks(Enumerable.Range(1, 6).ToList(), chunkSize: 3);

        Assert.That(chunks, Is.EqualTo(new[] { new[] { 1, 2, 3 }, new[] { 4, 5, 6 } }));
    }

    [Test]
    public void ASourceSmallerThanAChunk_IsOneChunk() {
        var chunks = Chunks(new List<int> { 1, 2 }, chunkSize: 10);

        Assert.That(chunks, Is.EqualTo(new[] { new[] { 1, 2 } }));
    }

    [Test]
    public void AnEmptySource_HasNoChunks_AndItsFirstChunkIsEmpty() {
        var chunked = new ChunkedList<int>(new List<int>(), 4);

        Assert.That(Chunks(new List<int>(), 4), Is.Empty);
        Assert.That(chunked.First().Count, Is.Zero);
    }

    [Test]
    public void First_IsTheFirstChunk() {
        var chunked = new ChunkedList<int>(Enumerable.Range(1, 7).ToList(), 3);

        Assert.That(chunked.First().ToArray(), Is.EqualTo(new[] { 1, 2, 3 }));
    }

    [Test]
    public void AChunk_IsAViewOfTheSource_NotACopy() {
        var source = new List<int> { 1, 2, 3, 4 };
        var chunk = new ChunkedList<int>(source, 2).First();

        source[1] = 20;

        Assert.That(chunk[1], Is.EqualTo(20));
    }

    [Test]
    public void ASegment_IndexesAndEnumeratesFromItsOffset() {
        var segment = new ListSegment<int>(new List<int> { 1, 2, 3, 4, 5 }, offset: 1, count: 3);

        Assert.That(segment.Count, Is.EqualTo(3));
        Assert.That(segment[0], Is.EqualTo(2));
        Assert.That(segment[2], Is.EqualTo(4));
        Assert.That(segment.ToArray(), Is.EqualTo(new[] { 2, 3, 4 }));
    }

    [Test]
    public void ASegmentPastTheEndOfItsSource_IsRefused() {
        var source = new List<int> { 1, 2, 3 };

        Assert.Throws<ArgumentOutOfRangeException>(() => _ = new ListSegment<int>(source, offset: 2, count: 2));
        Assert.DoesNotThrow(() => _ = new ListSegment<int>(source, offset: 3, count: 0));
    }

    private static int[][] Chunks(List<int> source, int chunkSize) {
        var result = new List<int[]>();
        foreach (var chunk in new ChunkedList<int>(source, chunkSize))
            result.Add(chunk.ToArray());
        return result.ToArray();
    }
}
