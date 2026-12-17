using System;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Vecerdi.Extensions.UnityCore.Tests;

[TestFixture]
public sealed class TaskPolyfillsTests {
    private static readonly TimeSpan s_Timeout = TimeSpan.FromSeconds(5);

    [Test]
    public void WaitAsync_CompletedTask_ReturnsSameInstance() {
        var task = Task.FromResult(42);
        using var cts = new CancellationTokenSource();

        Assert.That(task.WaitAsync(cts.Token), Is.SameAs(task));
    }

    [Test]
    public void WaitAsync_TokenThatCannotBeCancelled_ReturnsSameInstance() {
        var task = new TaskCompletionSource<int>().Task;

        Assert.That(task.WaitAsync(CancellationToken.None), Is.SameAs(task));
    }

    [Test]
    public void WaitAsync_AlreadyCancelledToken_ReturnsCancelledTask() {
        var task = new TaskCompletionSource<int>().Task;
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var waited = task.WaitAsync(cts.Token);

        Assert.That(waited.IsCanceled, Is.True);
    }

    [Test]
    public void WaitAsync_CancelledWhilePending_CancelsWithTheToken() {
        var source = new TaskCompletionSource<int>();
        using var cts = new CancellationTokenSource();

        var waited = source.Task.WaitAsync(cts.Token);
        Assert.That(waited.IsCompleted, Is.False);
        cts.Cancel();

        var exception = Assert.Throws<AggregateException>(() => waited.Wait(s_Timeout)).GetBaseException();
        Assert.That(exception, Is.InstanceOf<OperationCanceledException>());
        Assert.That(((OperationCanceledException)exception).CancellationToken, Is.EqualTo(cts.Token));
        Assert.That(source.Task.IsCompleted, Is.False, "cancelling the wait must not touch the source");
    }

    [Test]
    public void WaitAsync_SourceCompletesFirst_PassesTheResultThrough() {
        var source = new TaskCompletionSource<int>();
        using var cts = new CancellationTokenSource();

        var waited = source.Task.WaitAsync(cts.Token);
        source.SetResult(42);

        Assert.That(waited.Wait(s_Timeout), Is.True);
        Assert.That(waited.Result, Is.EqualTo(42));
    }

    [Test]
    public void WaitAsync_SourceFaults_PropagatesTheException() {
        var source = new TaskCompletionSource<int>();
        using var cts = new CancellationTokenSource();

        var waited = ((Task)source.Task).WaitAsync(cts.Token);
        source.SetException(new InvalidOperationException("boom"));

        var exception = Assert.Throws<AggregateException>(() => waited.Wait(s_Timeout)).GetBaseException();
        Assert.That(exception, Is.InstanceOf<InvalidOperationException>().With.Message.EqualTo("boom"));
    }
}
