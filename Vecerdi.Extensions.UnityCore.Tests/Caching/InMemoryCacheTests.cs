using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using Vecerdi.Extensions.UnityCore.Caching;

namespace Vecerdi.Extensions.UnityCore.Tests.Caching;

[TestFixture]
public sealed class InMemoryCacheTests {
    private static readonly TimeSpan s_TenSeconds = TimeSpan.FromSeconds(10);
    private static readonly long s_Second = Stopwatch.Frequency;

    private long m_Now;
    private List<string> m_Evicted = null!;

    [SetUp]
    public void SetUp() {
        m_Now = 0;
        m_Evicted = [];
    }

    private InMemoryCache<string, int> Create(IEqualityComparer<string>? comparer = null) {
        return new InMemoryCache<string, int>(s_TenSeconds, comparer, (key, value) => m_Evicted.Add($"{key}={value}"), () => m_Now);
    }

    [Test]
    public void AnEntry_IsFound_UntilItsTimeToLiveHasPassed() {
        var cache = Create();
        cache.Set("a", 1);

        m_Now += 10 * s_Second;
        Assert.That(cache.TryGetValue("a", out var value), Is.True);
        Assert.That(value, Is.EqualTo(1));
        Assert.That(cache.ContainsKey("a"), Is.True);

        m_Now += 1;
        Assert.That(cache.TryGetValue("a", out _), Is.False);
        Assert.That(cache.GetValueOrDefault("a"), Is.EqualTo(0));
        Assert.That(cache.Count, Is.EqualTo(0), "looking it up dropped it");
        Assert.That(m_Evicted, Is.EqualTo(new[] { "a=1" }));
    }

    [Test]
    public void Set_RestartsTheTimeToLive_AndReportsTheReplacedValue() {
        var cache = Create();
        cache.Set("a", 1);
        m_Now += 8 * s_Second;
        cache.Set("a", 2);
        m_Now += 8 * s_Second;

        Assert.That(cache.GetValueOrDefault("a"), Is.EqualTo(2));
        Assert.That(m_Evicted, Is.EqualTo(new[] { "a=1" }));
    }

    [Test]
    public void ADefaultValue_CanBeCached() {
        var cache = new InMemoryCache<int, string?>(s_TenSeconds);
        cache.Set(7, null);

        Assert.That(cache.TryGetValue(7, out var value), Is.True, "a cached null is a hit");
        Assert.That(value, Is.Null);
        Assert.That(cache.TryGetValue(8, out _), Is.False);
    }

    [Test]
    public void GetOrAdd_RunsTheFactoryOnlyOnAMiss() {
        var cache = Create();
        var runs = 0;

        Assert.That(cache.GetOrAdd("a", _ => ++runs), Is.EqualTo(1));
        Assert.That(cache.GetOrAdd("a", _ => ++runs), Is.EqualTo(1));

        m_Now += 11 * s_Second;
        Assert.That(cache.GetOrAdd("a", _ => ++runs), Is.EqualTo(2));
        Assert.That(m_Evicted, Is.EqualTo(new[] { "a=1" }));
    }

    [Test]
    public void Evict_DropsTheNamedEntries() {
        var cache = Create();
        cache.Set("a", 1);
        cache.Set("b", 2);
        cache.Set("c", 3);

        Assert.That(cache.Evict("a"), Is.True);
        Assert.That(cache.Evict("a"), Is.False);
        Assert.That(cache.Evict(new[] { "b", "missing", "c" }), Is.EqualTo(2));
        Assert.That(cache.Count, Is.EqualTo(0));
        Assert.That(m_Evicted, Is.EqualTo(new[] { "a=1", "b=2", "c=3" }));
    }

    [Test]
    public void Clear_DropsEverything() {
        var cache = Create();
        cache.Set("a", 1);
        cache.Set("b", 2);
        cache.Clear();

        Assert.That(cache.Count, Is.EqualTo(0));
        Assert.That(m_Evicted.OrderBy(static e => e), Is.EqualTo(new[] { "a=1", "b=2" }));
    }

    [Test]
    public void EvictExpired_DropsOnlyWhatHasExpired() {
        var cache = Create();
        cache.Set("old", 1);
        m_Now += 6 * s_Second;
        cache.Set("new", 2);
        m_Now += 6 * s_Second;

        Assert.That(cache.EvictExpired(), Is.EqualTo(1));
        Assert.That(cache.Count, Is.EqualTo(1));
        Assert.That(cache.ContainsKey("new"), Is.True);
        Assert.That(m_Evicted, Is.EqualTo(new[] { "old=1" }));
    }

    [Test]
    public void Writing_SweepsExpiredEntries_SoThatUnreadKeysDontPileUp() {
        var cache = Create();
        for (var i = 0; i < 100; i++) {
            cache.Set($"key{i}", i);
        }

        m_Now += 11 * s_Second;
        cache.Set("fresh", 1);

        Assert.That(cache.Count, Is.EqualTo(1));
        Assert.That(m_Evicted, Has.Count.EqualTo(100));
    }

    [Test]
    public void Writing_SweepsAtMostOncePerTimeToLive() {
        var cache = Create();
        m_Now = 5 * s_Second;
        cache.Set("early", 1);
        m_Now = 11 * s_Second;
        cache.Set("b", 2); // a sweep is due, and finds nothing expired

        m_Now = 16 * s_Second;
        cache.Set("c", 3); // "early" has expired, but the last sweep was 5 s ago
        Assert.That(cache.Count, Is.EqualTo(3));
        Assert.That(m_Evicted, Is.Empty);

        m_Now = 22 * s_Second;
        cache.Set("d", 4); // due again: "early" and "b" go
        Assert.That(cache.Count, Is.EqualTo(2));
        Assert.That(m_Evicted.OrderBy(static e => e), Is.EqualTo(new[] { "b=2", "early=1" }));
    }

    [Test]
    public void AComparer_DecidesWhichKeysAreTheSame() {
        var cache = Create(StringComparer.OrdinalIgnoreCase);
        cache.Set("Movies/Alien.mkv", 1);

        Assert.That(cache.GetValueOrDefault("movies/alien.MKV"), Is.EqualTo(1));
    }

    [Test]
    public void TheEvictionCallback_CanUseTheCache() {
        InMemoryCache<string, int>? cache = null;
        cache = new InMemoryCache<string, int>(s_TenSeconds, null, (key, _) => cache!.Evict(key + "-thumbnail"));
        cache.Set("a", 1);
        cache.Set("a-thumbnail", 2);

        Assert.DoesNotThrow(() => cache.Evict("a"));
        Assert.That(cache.Count, Is.EqualTo(0));
    }

    [Test]
    public void WithoutACallback_NothingIsDisposed() {
        var cache = new InMemoryCache<int, Disposable>(s_TenSeconds);
        var value = new Disposable();
        cache.Set(1, value);
        cache.Set(1, new Disposable());
        cache.Clear();

        Assert.That(value.IsDisposed, Is.False, "a caller may still be using it");
    }

    private sealed class Disposable : IDisposable {
        public bool IsDisposed { get; private set; }
        public void Dispose() => IsDisposed = true;
    }
}
