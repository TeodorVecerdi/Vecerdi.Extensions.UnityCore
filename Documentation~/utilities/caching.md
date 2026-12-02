---
title: Caching
description: InMemoryCache and SingleValueCache -- thread-safe TTL caches with lazy eviction and an eviction callback.
order: 2
tags: [utilities, caching]
sources:
  - Core/Caching/InMemoryCache.cs
  - Core/Caching/SingleValueCache.cs
  - Tests/Caching/
---

# Caching

The `Vecerdi.Extensions.UnityCore.Caching` namespace provides two small time-to-live caches:
`InMemoryCache<TKey, TValue>` for keyed lookups and `SingleValueCache<TValue>` for the common
degenerate case of caching exactly one thing — a fetched configuration, a computed summary, an
expensive query result. Both take their TTL as a constructor argument and throw
`ArgumentOutOfRangeException` if it is not greater than zero, both are thread-safe via an
internal lock, and neither runs a background timer: expiry is checked lazily, whenever an entry
is touched. They need nothing from the engine (the assembly is `Vecerdi.Extensions.Core`).

```csharp
using Vecerdi.Extensions.UnityCore.Caching;

var summaries = new InMemoryCache<string, LibrarySummary>(TimeSpan.FromMinutes(5));
```

## Lazy eviction

An entry expires when more than the TTL has passed since it was last set. The TTL is measured on
a monotonic clock, so changing the system time neither expires an entry early nor keeps it alive.
Nothing happens at the moment of expiry — the entry is removed the next time something looks at
it: `TryGetValue`, `ContainsKey`, `GetOrAdd`, and their single-value counterparts all evict an
expired entry they encounter before reporting a miss. `Count` is the honest exception: it reports
the raw entry count, *including* expired entries nobody has touched yet.

`InMemoryCache` also sweeps itself when written to, at most once per TTL, so entries for keys
nobody asks for again are dropped without anyone calling `EvictExpired()`.

## Values that need releasing

The caches do not own their values and never dispose one. If a dropped value holds something that
needs releasing, pass a callback as the constructor's `onEvicted` argument. It is called once for
every entry the cache drops — by expiry, by `Evict`, by being replaced through `Set`, or by
`Clear` — outside the cache's lock, on the thread whose call dropped the entry:

```csharp
var previews = new InMemoryCache<string, PreviewImage>(TimeSpan.FromMinutes(5), onEvicted: static (_, image) => image.Dispose());
```

> [!WARNING]
> An entry can be dropped while a caller still holds the value it read a moment ago: expiry and
> `Set` on another thread do not wait for readers. Release in `onEvicted` only what no reader
> keeps using after its call returns; for anything held longer, count references in the value
> itself and have the callback give up the cache's one.

## InMemoryCache&lt;TKey, TValue&gt;

| Member | Description |
|---|---|
| `Count` | Number of entries, including expired ones not yet evicted |
| `TryGetValue(TKey, out TValue)` | `true` and the value when present and fresh; evicts on the way out if expired |
| `GetValueOrDefault(TKey)` | The value, or `default` on a miss |
| `Set(TKey, TValue)` | Inserts or replaces, starting the entry's TTL now |
| `GetOrAdd(TKey, Func<TKey, TValue>)` | Returns the fresh value or runs the factory and caches the result |
| `Evict(TKey)` / `Evict(IEnumerable<TKey>)` | Removes one entry (`true` if found) or several (returns the count removed) |
| `EvictExpired()` | Manual sweep; removes every expired entry and returns how many |
| `ContainsKey(TKey)` | `true` if a fresh entry exists; evicts an expired one it finds |
| `Clear()` | Removes everything |

The constructor also takes an `IEqualityComparer<TKey>`, for keys such as case-insensitive paths.

`GetOrAdd` runs its factory *inside* the lock. That guarantees the factory executes exactly once
per miss even under concurrency, but it also means every other cache operation blocks until the
factory returns — keep factories cheap, and never block inside one on work that itself touches
the cache.

Call `EvictExpired()` yourself only for a cache that is read but rarely written while it holds
large values: the sweep on write does not run then.

## SingleValueCache&lt;TValue&gt;

The single-value cache is the same contract minus the key:

| Member | Description |
|---|---|
| `HasValue` | `true` if a fresh value is cached; evicts an expired one it finds |
| `TryGetValue(out TValue)` | `true` and the value when fresh |
| `GetValueOrDefault()` | The value, or `default` |
| `Set(TValue)` | Replaces the value |
| `GetOrSet(Func<TValue>)` | Returns the fresh value or runs the factory inside the lock and caches the result |
| `GetOrSetAsync(Func<ValueTask<TValue>>)` | Async variant; the factory runs *outside* the lock, once per miss — see below |
| `Clear()` | Removes the value |

```csharp
using System.Threading.Tasks;
using Vecerdi.Extensions.UnityCore.Caching;

private readonly SingleValueCache<LibraryStats> m_StatsCache = new(TimeSpan.FromSeconds(30));

public ValueTask<LibraryStats> GetStatsAsync(CancellationToken cancellationToken) {
    return m_StatsCache.GetOrSetAsync(() => ComputeStatsAsync(cancellationToken));
}
```

`GetOrSetAsync` cannot hold a lock across an `await`, so it checks the cache under the lock,
releases it, awaits the factory, and re-acquires the lock to store the result. The factory still
runs only once per miss: a caller that misses while another caller's factory is running waits
for that one and gets the same value, or the same exception. A hit completes synchronously and
allocates nothing, which is why the method returns a `ValueTask`: await it once, right away.

> [!NOTE]
> The token a waiting caller passed to its own factory plays no part, because its factory never
> runs: the call under way belongs to whoever started it, and cancelling that one fails everyone
> waiting on it. `Set` or `Clear` while a factory is running wins over it: the factory's result
> goes to the callers waiting for it and is not cached.
