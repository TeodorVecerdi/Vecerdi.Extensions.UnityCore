---
title: Caching
description: Two thread-safe caches that drop their values after a set time, one keyed and one holding a single value.
order: 2
tags: [utilities, caching]
sources:
  - Vecerdi.Extensions.Core/Caching/InMemoryCache.cs
  - Vecerdi.Extensions.Core/Caching/SingleValueCache.cs
  - Vecerdi.Extensions.UnityCore.Tests/Caching/InMemoryCacheTests.cs
  - Vecerdi.Extensions.UnityCore.Tests/Caching/SingleValueCacheTests.cs
---

# Caching

`InMemoryCache<TKey, TValue>` keeps values by key, and `SingleValueCache<TValue>` keeps one
value. Both drop a value a fixed time after it was set. Use them for results that are expensive
to produce and can be a little out of date, such as a profile fetched from a server.

Both are in the `Vecerdi.Extensions.UnityCore.Caching` namespace, and both can be used from any
thread.

```csharp
using System;
using Vecerdi.Extensions.UnityCore.Caching;

public sealed class ProfileStore {
    private readonly InMemoryCache<string, Profile> m_Profiles = new(TimeSpan.FromMinutes(5));

    public Profile GetProfile(string playerId) {
        return m_Profiles.GetOrAdd(playerId, static id => Profile.Load(id));
    }

    public void OnProfileEdited(string playerId) {
        m_Profiles.Evict(playerId);
    }
}
```

## Expiry

The constructor takes the time-to-live. It has to be greater than zero, or the constructor
throws `ArgumentOutOfRangeException`.

- A value expires when the time-to-live has passed since it was set. Reading a value does not
  extend its time. Setting it again does.
- Changing the system clock has no effect on when a value expires.
- The caches have no timer. An expired value is dropped the next time it is looked up.
- `InMemoryCache` also removes every expired entry when it is written to, at most once per
  time-to-live. Entries that are never looked up again are removed this way.

## InMemoryCache

| Member | Description |
|---|---|
| `TryGetValue(TKey, out TValue)` | Gets the value for a key. Returns `false` if there is none or it has expired |
| `GetValueOrDefault(TKey)` | The value for a key, or `default` if there is none or it has expired |
| `ContainsKey(TKey)` | Whether the key has a value that has not expired |
| `Set(TKey, TValue)` | Stores a value, replacing any value the key had, and starts its time-to-live |
| `GetOrAdd(TKey, Func<TKey, TValue>)` | Returns the value for a key. If there is none, calls the factory, stores its result and returns it |
| `Evict(TKey)` | Removes a key. Returns whether it was there |
| `Evict(IEnumerable<TKey>)` | Removes several keys. Returns how many were there |
| `EvictExpired()` | Removes every expired entry. Returns how many there were |
| `Clear()` | Removes every entry |
| `Count` | The number of entries, including expired ones that have not been removed yet |

The constructor's optional `comparer` argument is an `IEqualityComparer<TKey>` that decides
which keys are equal, for example `StringComparer.OrdinalIgnoreCase`.

`GetOrAdd` calls the factory while it holds the cache's lock. The factory runs once per missing
key, and every other call on the cache, from any thread, waits until it returns. Keep the
factory short. If the factory throws, nothing is stored and the exception reaches the caller.
`GetOrAdd` throws `ArgumentNullException` for a null factory.

Call `EvictExpired()` on a cache that is read often and seldom written, where the removal on
write does not run.

## SingleValueCache

| Member | Description |
|---|---|
| `TryGetValue(out TValue)` | Gets the value. Returns `false` if there is none or it has expired |
| `GetValueOrDefault()` | The value, or `default` if there is none or it has expired |
| `HasValue` | Whether there is a value that has not expired |
| `Set(TValue)` | Stores a value, replacing the current one, and starts its time-to-live |
| `GetOrSet(Func<TValue>)` | Returns the value. If there is none, calls the factory, stores its result and returns it |
| `GetOrSetAsync(Func<ValueTask<TValue>>)` | The same, with an asynchronous factory |
| `Clear()` | Removes the value |

`GetOrSet` calls the factory while it holds the lock, in the same way as
`InMemoryCache.GetOrAdd`.

### GetOrSetAsync

`GetOrSetAsync` takes a factory that returns a `ValueTask<TValue>` and returns one itself:

```csharp
using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Vecerdi.Extensions.UnityCore.Caching;

public sealed class LeaderboardClient {
    private readonly SingleValueCache<Leaderboard> m_Cache = new(TimeSpan.FromSeconds(30));

    public async UniTask<Leaderboard> GetLeaderboardAsync(CancellationToken cancellationToken) {
        return await m_Cache.GetOrSetAsync(async () => await DownloadAsync(cancellationToken));
    }

    private UniTask<Leaderboard> DownloadAsync(CancellationToken cancellationToken) {
        // ...
    }
}
```

- The factory runs outside the lock, so other calls on the cache do not wait for it.
- The factory runs once per miss. A caller that misses while another caller's factory is
  running waits for that factory and gets its result, or its exception. Its own factory is not
  called, so its own cancellation token is not used.
- If the factory throws, nothing is stored, and the next call runs a factory again.
- If `Set` or `Clear` is called while the factory is running, the factory's result is returned
  to the callers waiting for it and is not stored.
- Await the returned `ValueTask` once, and do it straight away. When the value is already
  cached, it completes synchronously.

## Releasing values

The caches never dispose a value. To release what a value holds when the cache drops it, pass
an `onEvicted` callback to the constructor. `InMemoryCache` calls it with the key and the value,
and `SingleValueCache` with the value.

```csharp
private readonly InMemoryCache<string, Profile> m_Profiles = new(
    TimeSpan.FromMinutes(5),
    onEvicted: static (_, profile) => profile.Dispose());
```

The callback is called once for each value the cache drops: one that expired, was replaced by
`Set`, was removed by `Evict`, or was removed by `Clear`. It runs after the cache has released
its lock, on the thread whose call dropped the value, so it can use the cache.

> [!WARNING]
> A value can be dropped while another caller is still using it. A caller that read the value a
> moment ago keeps its reference after the entry expires or is replaced. Release in `onEvicted`
> only things that no caller uses after its call to the cache returns.

A result of `GetOrSetAsync` that was not stored, because `Set` or `Clear` ran first, was never
in the cache, so `onEvicted` is not called for it.

## See also

- [Value containers](value-containers.md): `Box` and `OptionalValue`.
- [Utilities](README.md): the other utility pages.
