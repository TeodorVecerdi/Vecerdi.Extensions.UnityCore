using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using NUnit.Framework;
using Vecerdi.Extensions.UnityCore.Caching;

namespace Vecerdi.Extensions.UnityCore.Tests.Caching;

[TestFixture]
public sealed class SingleValueCacheTests {
    private static readonly TimeSpan s_Long = TimeSpan.FromMinutes(5);

    [Test]
    public async Task GetOrSetAsync_OnAHit_DoesNotRunTheFactory() {
        var cache = new SingleValueCache<string>(s_Long);
        cache.Set("cached");

        var pending = cache.GetOrSetAsync(static () => throw new InvalidOperationException("the factory ran"));

        Assert.That(pending.IsCompletedSuccessfully, Is.True, "a hit completes without awaiting anything");
        Assert.That(await pending, Is.EqualTo("cached"));
    }

    [Test]
    public async Task GetOrSetAsync_ConcurrentMisses_RunTheFactoryOnce_AndShareItsValue() {
        var cache = new SingleValueCache<object>(s_Long);
        var gate = new TaskCompletionSource<object>();
        var runs = 0;
        Func<ValueTask<object>> factory = () => {
            runs++;
            return new ValueTask<object>(gate.Task);
        };

        var first = cache.GetOrSetAsync(factory).AsTask();
        var second = cache.GetOrSetAsync(factory).AsTask();
        var third = cache.GetOrSetAsync(factory).AsTask();
        Assert.That(runs, Is.EqualTo(1));
        Assert.That(first.IsCompleted || second.IsCompleted || third.IsCompleted, Is.False);

        var value = new object();
        gate.SetResult(value);

        Assert.That(await first, Is.SameAs(value));
        Assert.That(await second, Is.SameAs(value));
        Assert.That(await third, Is.SameAs(value));
        Assert.That(cache.GetValueOrDefault(), Is.SameAs(value));
        Assert.That(runs, Is.EqualTo(1));
    }

    [Test]
    public async Task GetOrSetAsync_ConcurrentMisses_EvictNothing() {
        var evicted = new List<string>();
        var cache = new SingleValueCache<string>(s_Long, evicted.Add);
        var gate = new TaskCompletionSource<string>();
        Func<ValueTask<string>> factory = () => new ValueTask<string>(gate.Task);

        var first = cache.GetOrSetAsync(factory).AsTask();
        var second = cache.GetOrSetAsync(factory).AsTask();
        gate.SetResult("made once");

        await first;
        await second;
        Assert.That(evicted, Is.Empty, "one factory, one value: nothing was replaced");
    }

    [Test]
    public async Task GetOrSetAsync_WhenTheFactoryFails_EveryWaiterSeesIt_AndTheNextCallRunsAgain() {
        var cache = new SingleValueCache<string>(s_Long);
        var gate = new TaskCompletionSource<string>();
        Func<ValueTask<string>> failing = () => new ValueTask<string>(gate.Task);

        var first = cache.GetOrSetAsync(failing).AsTask();
        var second = cache.GetOrSetAsync(failing).AsTask();
        gate.SetException(new InvalidOperationException("boom"));

        foreach (var task in new[] { first, second }) {
            try {
                await task;
                Assert.Fail("Expected InvalidOperationException.");
            } catch (InvalidOperationException exception) {
                Assert.That(exception.Message, Is.EqualTo("boom"));
            }
        }

        Assert.That(cache.HasValue, Is.False, "a failure caches nothing");
        Assert.That(await cache.GetOrSetAsync(static () => new ValueTask<string>("recovered")), Is.EqualTo("recovered"));
    }

    [Test]
    public async Task Set_WhileAFactoryRuns_WinsOverItsResult() {
        var cache = new SingleValueCache<string>(s_Long);
        var gate = new TaskCompletionSource<string>();

        var pending = cache.GetOrSetAsync(() => new ValueTask<string>(gate.Task)).AsTask();
        cache.Set("set by hand");
        gate.SetResult("from the factory");

        Assert.That(await pending, Is.EqualTo("from the factory"), "the caller still gets what its factory made");
        Assert.That(cache.GetValueOrDefault(), Is.EqualTo("set by hand"));
    }

    [Test]
    public async Task Clear_WhileAFactoryRuns_LeavesTheCacheEmpty() {
        var cache = new SingleValueCache<string>(s_Long);
        var gate = new TaskCompletionSource<string>();

        var pending = cache.GetOrSetAsync(() => new ValueTask<string>(gate.Task)).AsTask();
        cache.Clear();
        gate.SetResult("stale");

        Assert.That(await pending, Is.EqualTo("stale"));
        Assert.That(cache.HasValue, Is.False);
    }

    [Test]
    public void GetOrSet_RunsTheFactoryOnlyOnAMiss() {
        var cache = new SingleValueCache<int>(s_Long);
        var runs = 0;

        Assert.That(cache.GetOrSet(() => ++runs), Is.EqualTo(1));
        Assert.That(cache.GetOrSet(() => ++runs), Is.EqualTo(1));
    }

    [Test]
    public void AValue_Expires_AfterItsTimeToLive() {
        var now = 0L;
        var cache = new SingleValueCache<string>(TimeSpan.FromSeconds(10), null, () => now);
        cache.Set("value");

        now += 10 * Stopwatch.Frequency;
        Assert.That(cache.TryGetValue(out var value), Is.True, "still within its time-to-live");
        Assert.That(value, Is.EqualTo("value"));

        now += 1;
        Assert.That(cache.HasValue, Is.False);
        Assert.That(cache.GetValueOrDefault(), Is.Null);
    }

    [Test]
    public void Set_RestartsTheTimeToLive() {
        var now = 0L;
        var cache = new SingleValueCache<string>(TimeSpan.FromSeconds(10), null, () => now);
        cache.Set("first");
        now += 8 * Stopwatch.Frequency;
        cache.Set("second");
        now += 8 * Stopwatch.Frequency;

        Assert.That(cache.GetValueOrDefault(), Is.EqualTo("second"));
    }

    [Test]
    public void EveryDroppedValue_IsReported_Once() {
        var now = 0L;
        var evicted = new List<string>();
        var cache = new SingleValueCache<string>(TimeSpan.FromSeconds(10), evicted.Add, () => now);

        cache.Set("replaced");
        cache.Set("cleared");
        cache.Clear();
        cache.Clear();
        cache.Set("expired");
        now += 11 * Stopwatch.Frequency;
        Assert.That(cache.HasValue, Is.False);
        Assert.That(cache.HasValue, Is.False);

        Assert.That(evicted, Is.EqualTo(new[] { "replaced", "cleared", "expired" }));
    }

    [Test]
    public void TheCache_NeverDisposesAValue() {
        var cache = new SingleValueCache<Disposable>(s_Long);
        var old = new Disposable();
        cache.Set(old);
        cache.Set(new Disposable());
        cache.Clear();

        Assert.That(old.IsDisposed, Is.False, "a caller may still be using it");
    }

    [Test]
    public void TheEvictionCallback_CanUseTheCache() {
        SingleValueCache<string>? cache = null;
        cache = new SingleValueCache<string>(s_Long, _ => cache!.GetValueOrDefault());

        cache.Set("one");
        Assert.DoesNotThrow(() => cache.Set("two"));
    }

    [Test]
    public void ATimeToLive_MustBePositive() {
        Assert.That(() => new SingleValueCache<int>(TimeSpan.Zero), Throws.InstanceOf<ArgumentOutOfRangeException>());
        Assert.That(() => new InMemoryCache<int, int>(TimeSpan.FromSeconds(-1)), Throws.InstanceOf<ArgumentOutOfRangeException>());
        Assert.DoesNotThrow(() => new SingleValueCache<int>(TimeSpan.MaxValue).Set(1));
    }

    private sealed class Disposable : IDisposable {
        public bool IsDisposed { get; private set; }
        public void Dispose() => IsDisposed = true;
    }
}
