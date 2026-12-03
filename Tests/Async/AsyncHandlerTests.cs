using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using Vecerdi.Extensions.UnityCore.Async;
using Vecerdi.Extensions.UnityCore.Extensions;

namespace Vecerdi.Extensions.UnityCore.Tests.Async;

[TestFixture]
public sealed class AsyncHandlerTests {
    [Test]
    public void Create_MakesTheHandlerActive_AndDisposeEndsIt() {
        var handler = new AsyncHandler();
        Assert.That(handler.IsActive, Is.False);

        var scope = handler.Create();
        Assert.That(handler.IsActive, Is.True);
        Assert.That(scope.Token.IsCancellationRequested, Is.False);

        scope.Dispose();
        Assert.That(handler.IsActive, Is.False);
    }

    [Test]
    public void Create_CancelsThePreviousScope() {
        var handler = new AsyncHandler();
        using var first = handler.Create();

        using var second = handler.Create();

        Assert.That(first.Token.IsCancellationRequested, Is.True);
        Assert.That(second.Token.IsCancellationRequested, Is.False);
        Assert.That(handler.IsActive, Is.True);
    }

    [Test]
    public void Cancel_CancelsTheScope_AndTheHandlerIsNoLongerActive() {
        var handler = new AsyncHandler();
        var scope = handler.Create();

        handler.Cancel();

        Assert.That(handler.IsActive, Is.False);
        // The scope's owner can still read the token to find out, and dispose the scope as usual.
        Assert.That(scope.Token.IsCancellationRequested, Is.True);
        Assert.DoesNotThrow(scope.Dispose);
    }

    [Test]
    public void Cancel_ThenDisposingTheOldScope_LeavesANewerScopeActive() {
        var handler = new AsyncHandler();
        var old = handler.Create();
        handler.Cancel();
        using var current = handler.Create();

        old.Dispose();

        Assert.That(handler.IsActive, Is.True);
        Assert.That(current.Token.IsCancellationRequested, Is.False);
    }

    [Test]
    public void Cancel_WithNoScope_DoesNothing() {
        var handler = new AsyncHandler();

        Assert.DoesNotThrow(handler.Cancel);
        Assert.That(handler.IsActive, Is.False);
    }

    [Test]
    public void Scope_IsCancelledByTheTokenItWasCreatedWith() {
        var handler = new AsyncHandler();
        using var source = new CancellationTokenSource();
        using var scope = handler.Create(source.Token);

        source.Cancel();

        Assert.That(scope.Token.IsCancellationRequested, Is.True);
    }

    [Test]
    public async Task SelectAsync_WithAnAsyncSelectorOnAList_AwaitsEveryResult() {
        IEnumerable<int> doubled = await Numbers().SelectAsync(static async number => {
            await UniTask.CompletedTask;
            return number * 2;
        });

        Assert.That(doubled.ToArray(), Is.EqualTo(new[] { 2, 4, 6 }));
    }

    [Test]
    public async Task AsyncLinq_ChainsFromAUniTaskAndAfterOrdering() {
        List<int> result = await Numbers()
            .WhereAsync(static number => number != 2)
            .OrderByDescendingAsync(static number => number)
            .SelectAsync(static number => number * 10)
            .ToListAsync();
        Dictionary<int, string> byNumber = await Numbers().OrderByAsync(static number => -number).ToDictionaryAsync(static number => number, static number => number.ToString());

        Assert.That(result, Is.EqualTo(new[] { 30, 10 }));
        Assert.That(byNumber.Keys, Is.EquivalentTo(new[] { 1, 2, 3 }));
    }

    [Test]
    public async Task AsyncLinq_AcceptsATaskSource() {
        var source = Task.FromResult(new List<int> { 3, 1, 2 });
        var enumerable = Task.FromResult<IEnumerable<int>>(new[] { 1, 1, 2 });

        List<int> ordered = await source.OrderByAsync(static number => number).ToListAsync();
        HashSet<int> unique = await enumerable.ToHashSetAsync();
        IEnumerable<int> doubled = await source.SelectAsync(static async number => {
            await UniTask.CompletedTask;
            return number * 2;
        });

        Assert.That(ordered, Is.EqualTo(new[] { 1, 2, 3 }));
        Assert.That(unique, Is.EquivalentTo(new[] { 1, 2 }));
        Assert.That(doubled.ToArray(), Is.EqualTo(new[] { 6, 2, 4 }));
    }

    private static async UniTask<List<int>> Numbers() {
        await UniTask.CompletedTask;
        return new List<int> { 1, 2, 3 };
    }
}
