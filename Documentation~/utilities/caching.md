---
title: Caching
description: InMemoryCache and SingleValueCache -- thread-safe TTL caches with lazy eviction and disposal of evicted values.
order: 2
tags: [utilities, caching]
sources:
  - Caching/InMemoryCache.cs
  - Caching/SingleValueCache.cs
---

# Caching

The `Vecerdi.Extensions.UnityCore.Caching` namespace provides two small time-to-live caches:
`InMemoryCache<TKey, TValue>` for keyed lookups and `SingleValueCache<TValue>` for the common
degenerate case of caching exactly one thing — a fetched configuration, a computed summary, an
expensive query result. Both take their TTL as a constructor argument and throw
`ArgumentOutOfRangeException` if it is not greater than zero, both are thread-safe via an
internal lock, and neither runs a background timer: expiry is checked lazily, whenever an entry
is touched.

```csharp
using Vecerdi.Extensions.UnityCore.Caching;

var thumbnails = new InMemoryCache<string, Texture2D>(TimeSpan.FromMinutes(5));
```

## Lazy eviction and value ownership

An entry expires when more than the TTL has passed since it was last set. Nothing happens at
that moment — the entry is removed the next time something looks at it: `TryGetValue`,
`ContainsKey`, `GetOrAdd`, and their single-value counterparts all evict an expired entry they
encounter before reporting a miss. `Count` is the honest exception: it reports the raw entry
count, *including* expired entries nobody has touched yet.

Both caches own their values' lifetimes: whenever an entry is evicted — by expiry, by `Evict`,
by being replaced through `Set`, or by `Clear` — a value that implements `IDisposable` is
disposed on the spot. That is a feature for caches of textures, streams, and handles, but it
cuts both ways: don't hand a value to the cache if something else still owns it, and don't hold
onto a disposable value you read from the cache past the point where it could expire.

## InMemoryCache&lt;TKey, TValue&gt;

| Member | Description |
|---|---|
| `Count` | Number of entries, including expired ones not yet evicted |
| `TryGetValue(TKey, out TValue)` | `true` and the value when present and fresh; evicts on the way out if expired |
| `GetValueOrDefault(TKey)` | The value, or `default` on a miss |
| `Set(TKey, TValue)` | Inserts or replaces, stamping the entry with the current time; disposes a replaced value |
| `GetOrAdd(TKey, Func<TKey, TValue>)` | Returns the fresh value or runs the factory and caches the result |
| `Evict(TKey)` / `Evict(IEnumerable<TKey>)` | Removes one entry (`true` if found) or several (returns the count removed) |
| `EvictExpired()` | Manual sweep; removes every expired entry and returns how many |
| `ContainsKey(TKey)` | `true` if a fresh entry exists; evicts an expired one it finds |
| `Clear()` | Removes and disposes everything |

`GetOrAdd` runs its factory *inside* the lock. That guarantees the factory executes exactly once
per miss even under concurrency, but it also means every other cache operation blocks until the
factory returns — keep factories cheap, and never block inside one on work that itself touches
the cache.

Call `EvictExpired()` from a periodic tick if the cache holds large values and its keys are
touched rarely — lazy eviction alone never frees an entry nobody asks for again.

## SingleValueCache&lt;TValue&gt;

The single-value cache is the same contract minus the key:

| Member | Description |
|---|---|
| `HasValue` | `true` if a fresh value is cached; evicts an expired one it finds |
| `TryGetValue(out TValue)` | `true` and the value when fresh |
| `GetValueOrDefault()` | The value, or `default` |
| `Set(TValue)` | Replaces the value, disposing the old one |
| `GetOrSet(Func<TValue>)` | Returns the fresh value or runs the factory inside the lock and caches the result |
| `GetOrSetAsync(Func<UniTask<TValue>>)` | Async variant; the factory runs *outside* the lock — see below |
| `Clear()` | Removes and disposes the value |

```csharp
using Cysharp.Threading.Tasks;
using Vecerdi.Extensions.UnityCore.Caching;

private readonly SingleValueCache<LibraryStats> m_StatsCache = new(TimeSpan.FromSeconds(30));

public UniTask<LibraryStats> GetStatsAsync(CancellationToken cancellationToken) {
    return m_StatsCache.GetOrSetAsync(() => ComputeStatsAsync(cancellationToken));
}
```

`GetOrSetAsync` cannot hold a lock across an `await`, so it checks the cache under the lock,
releases it, awaits the factory, and re-acquires the lock to store the result.

> [!WARNING]
> Because the async factory runs outside the lock, `GetOrSetAsync` does not deduplicate
> concurrent misses: two callers that both find the cache empty will both run the factory. Each
> stores its result as it finishes — the last writer wins, and storing disposes the previously
> cached value, which an earlier caller may have just received and still be using. If the value
> is disposable or the factory is expensive, serialize callers yourself (a shared in-flight
> `UniTask`, or a semaphore) rather than relying on the cache.
