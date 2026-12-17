using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using Vecerdi.Extensions.UnityCore.Extensions;

namespace Vecerdi.Extensions.UnityCore.Tests.Async;

/// <summary>
/// The LINQ operators on a task of a sequence. Each operator has the same eight sources; the tests go through all
/// eight for one operator and through one or two for the rest.
/// </summary>
[TestFixture]
public sealed class EnumerableAsyncExtensionsTests {
    private static readonly int[] s_Numbers = [3, 1, 2];

    [Test]
    public async Task ToListAsync_AcceptsAllEightSources() {
        var expected = new[] { 3, 1, 2 };

        Assert.That(await Sequence().ToListAsync(), Is.EqualTo(expected));
        Assert.That(await List().ToListAsync(), Is.EqualTo(expected));
        Assert.That(await Ordered().ToListAsync(), Is.EqualTo(new[] { 1, 2, 3 }));
        Assert.That(await SequenceValueTask().ToListAsync(), Is.EqualTo(expected));
        Assert.That(await ListValueTask().ToListAsync(), Is.EqualTo(expected));
        Assert.That(await OrderedValueTask().ToListAsync(), Is.EqualTo(new[] { 1, 2, 3 }));
        Assert.That(await SequenceTask().ToListAsync(), Is.EqualTo(expected));
        Assert.That(await ListTask().ToListAsync(), Is.EqualTo(expected));
    }

    [Test]
    public async Task AChain_FromAValueTask_ReturnsAUniTaskAtEveryStep() {
        UniTask<IEnumerable<int>> filtered = SequenceValueTask().WhereAsync(n => n != 2);
        UniTask<IOrderedEnumerable<int>> ordered = filtered.OrderByDescendingAsync(n => n);
        UniTask<List<int>> list = ordered.ToListAsync();

        Assert.That(await list, Is.EqualTo(new[] { 3, 1 }));
    }

    [Test]
    public async Task AValueTaskSource_ThatHasAlreadyCompleted_IsAccepted() {
        var completed = new ValueTask<List<int>>(new List<int> { 2, 1 });

        Assert.That(await completed.OrderByAsync(n => n).ToListAsync(), Is.EqualTo(new[] { 1, 2 }));
    }

    [Test]
    public async Task EveryOperator_AcceptsAValueTask() {
        Assert.That(await ListValueTask().ToHashSetAsync(), Is.EquivalentTo(new[] { 1, 2, 3 }));
        Assert.That((await ListValueTask().ToDictionaryAsync(n => n.ToString()))["3"], Is.EqualTo(3));
        Assert.That((await SequenceValueTask().ToDictionaryAsync(n => n, n => n * 10))[2], Is.EqualTo(20));
        Assert.That(await SequenceValueTask().SelectAsync(n => n * 10).ToListAsync(), Is.EqualTo(new[] { 30, 10, 20 }));
        Assert.That(await OrderedValueTask().SelectAsync(n => UniTask.FromResult(n * 10)).ToListAsync(), Is.EqualTo(new[] { 10, 20, 30 }));
        Assert.That(await ListValueTask().OrderByAsync(n => n).ToListAsync(), Is.EqualTo(new[] { 1, 2, 3 }));
    }

    [Test]
    public async Task ToListAsync_OnAList_ReturnsACopy() {
        var source = new List<int> { 1 };

        var copy = await UniTask.FromResult(source).ToListAsync();

        Assert.That(copy, Is.Not.SameAs(source));
        Assert.That(copy, Is.EqualTo(source));
    }

    [Test]
    public async Task AChain_FiltersOrdersAndProjects_LikeLinq() {
        var result = await Sequence()
            .WhereAsync(n => n != 2)
            .OrderByAsync(n => n)
            .SelectAsync(n => n * 10)
            .ToListAsync();

        Assert.That(result, Is.EqualTo(new[] { 10, 30 }));
    }

    [Test]
    public async Task OrderByDescendingAsync_OrdersFromTheLargestKey() {
        Assert.That(await List().OrderByDescendingAsync(n => n).ToListAsync(), Is.EqualTo(new[] { 3, 2, 1 }));
        Assert.That(await ListTask().OrderByAsync(n => n).ToListAsync(), Is.EqualTo(new[] { 1, 2, 3 }));
    }

    [Test]
    public async Task ThePredicate_RunsWhenTheResultIsEnumerated_NotWhenTheSourceIsAwaited() {
        var calls = 0;

        var filtered = await List().WhereAsync(n => {
            calls++;
            return n > 1;
        });

        Assert.That(calls, Is.Zero);
        Assert.That(filtered.ToList(), Is.EqualTo(new[] { 3, 2 }));
        Assert.That(calls, Is.EqualTo(3));
    }

    [Test]
    public async Task SelectAsync_WithAnAsyncSelector_ReturnsTheResultsInSourceOrder_WhateverOrderTheyFinishIn() {
        // The first element's task finishes last.
        var result = await List().SelectAsync(async n => {
            for (var i = 0; i < n; i++)
                await UniTask.Yield();
            return n * 10;
        });

        Assert.That(result, Is.EqualTo(new[] { 30, 10, 20 }));
    }

    [Test]
    public async Task SelectAsync_WithAnAsyncSelector_StartsEverySelectorBeforeAwaitingAny() {
        var started = 0;
        var startedWhenTheFirstFinished = -1;

        await List().SelectAsync(async n => {
            started++;
            await UniTask.Yield();
            if (startedWhenTheFirstFinished < 0)
                startedWhenTheFirstFinished = started;
            return n;
        });

        Assert.That(startedWhenTheFirstFinished, Is.EqualTo(3));
    }

    [Test]
    public async Task ToHashSetAsync_DropsDuplicates() {
        var set = await UniTask.FromResult(new List<int> { 1, 1, 2 }).ToHashSetAsync();

        Assert.That(set, Is.EquivalentTo(new[] { 1, 2 }));
    }

    [Test]
    public async Task ToDictionaryAsync_KeysTheElements_OrTheSelectedValues() {
        var byKey = await List().ToDictionaryAsync(n => n.ToString());
        var selected = await List().ToDictionaryAsync(n => n, n => n * 10);

        Assert.That(byKey["3"], Is.EqualTo(3));
        Assert.That(byKey, Has.Count.EqualTo(3));
        Assert.That(selected[2], Is.EqualTo(20));
    }

    [Test]
    public async Task ToDictionaryAsync_WithARepeatedKey_ThrowsAsLinqDoes() {
        try {
            await List().ToDictionaryAsync(_ => "same");
            Assert.Fail("Expected ArgumentException.");
        } catch (ArgumentException) { }
    }

    private static async UniTask<IEnumerable<int>> Sequence() {
        await UniTask.Yield();
        return s_Numbers;
    }

    private static async UniTask<List<int>> List() {
        await UniTask.Yield();
        return s_Numbers.ToList();
    }

    private static async UniTask<IOrderedEnumerable<int>> Ordered() {
        await UniTask.Yield();
        return s_Numbers.OrderBy(n => n);
    }

    private static async ValueTask<IEnumerable<int>> SequenceValueTask() {
        await UniTask.Yield();
        return s_Numbers;
    }

    private static async ValueTask<List<int>> ListValueTask() {
        await UniTask.Yield();
        return s_Numbers.ToList();
    }

    private static async ValueTask<IOrderedEnumerable<int>> OrderedValueTask() {
        await UniTask.Yield();
        return s_Numbers.OrderBy(n => n);
    }

    private static Task<IEnumerable<int>> SequenceTask() => Task.FromResult<IEnumerable<int>>(s_Numbers);

    private static Task<List<int>> ListTask() => Task.FromResult(s_Numbers.ToList());
}
