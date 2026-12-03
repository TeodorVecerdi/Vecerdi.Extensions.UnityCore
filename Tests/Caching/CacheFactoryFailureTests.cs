using System;
using System.Collections.Generic;
using System.Diagnostics;
using NUnit.Framework;
using Vecerdi.Extensions.UnityCore.Caching;

namespace Vecerdi.Extensions.UnityCore.Tests.Caching;

/// <summary>A factory that throws must not swallow the callback owed to the expired value it was replacing.</summary>
[TestFixture]
public sealed class CacheFactoryFailureTests {
    private static readonly TimeSpan s_TenSeconds = TimeSpan.FromSeconds(10);
    private static readonly long s_Second = Stopwatch.Frequency;

    [Test]
    public void InMemoryCache_GetOrAdd_WhenTheFactoryThrows_StillReportsTheExpiredEntry() {
        long now = 0;
        var evicted = new List<string>();
        var cache = new InMemoryCache<string, int>(s_TenSeconds, null, (key, value) => evicted.Add($"{key}={value}"), () => now);
        cache.Set("a", 1);
        now += 11 * s_Second;

        Assert.Throws<InvalidOperationException>(() => cache.GetOrAdd("a", static _ => throw new InvalidOperationException("the factory failed")));

        Assert.That(evicted, Is.EqualTo(new[] { "a=1" }));
        Assert.That(cache.ContainsKey("a"), Is.False);
    }

    [Test]
    public void SingleValueCache_GetOrSet_WhenTheFactoryThrows_StillReportsTheExpiredValue() {
        long now = 0;
        var evicted = new List<string>();
        var cache = new SingleValueCache<string>(s_TenSeconds, evicted.Add, () => now);
        cache.Set("old");
        now += 11 * s_Second;

        Assert.Throws<InvalidOperationException>(() => cache.GetOrSet(static () => throw new InvalidOperationException("the factory failed")));

        Assert.That(evicted, Is.EqualTo(new[] { "old" }));
        Assert.That(cache.HasValue, Is.False);
    }
}
