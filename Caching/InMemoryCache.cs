using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace Vecerdi.Extensions.UnityCore.Caching;

/// <summary>
/// A generic in-memory cache that stores items with automatic time-based eviction.
/// Items are evicted when they exceed the specified time-to-live (TTL) since their last update.
/// Eviction is performed lazily during access operations, not via background timers.
/// </summary>
/// <typeparam name="TKey">The type of the cache key.</typeparam>
/// <typeparam name="TValue">The type of the cached value.</typeparam>
public sealed class InMemoryCache<TKey, TValue>(TimeSpan timeToLive) where TKey : notnull {
    private readonly Dictionary<TKey, CacheEntry> m_Cache = new();
    private readonly TimeSpan m_TimeToLive = timeToLive > TimeSpan.Zero ? timeToLive : throw new ArgumentOutOfRangeException(nameof(timeToLive), "Time-to-live must be greater than zero.");
    private readonly object m_Lock = new();

    /// <summary>
    /// Gets the number of items currently in the cache (including expired items that haven't been evicted yet).
    /// </summary>
    public int Count {
        get {
            lock (m_Lock) {
                return m_Cache.Count;
            }
        }
    }

    /// <summary>
    /// Attempts to get a value from the cache.
    /// </summary>
    /// <param name="key">The cache key.</param>
    /// <param name="value">The cached value if found and not expired, otherwise the default value.</param>
    /// <returns><c>true</c> if the value was found and not expired; otherwise, <c>false</c>.</returns>
    public bool TryGetValue(TKey key, [MaybeNullWhen(false)] out TValue value) {
        lock (m_Lock) {
            if (m_Cache.TryGetValue(key, out var entry)) {
                if (IsExpired(entry)) {
                    m_Cache.Remove(key);
                    DisposeEntry(entry);
                    value = default;
                    return false;
                }

                value = entry.Value;
                return true;
            }

            value = default;
            return false;
        }
    }

    /// <summary>
    /// Gets a value from the cache, or returns the default value if not found or expired.
    /// </summary>
    /// <param name="key">The cache key.</param>
    /// <returns>The cached value if found and not expired, otherwise the default value.</returns>
    public TValue? GetValueOrDefault(TKey key) {
        TryGetValue(key, out var value);
        return value;
    }

    /// <summary>
    /// Sets or updates a value in the cache with the current timestamp.
    /// </summary>
    /// <param name="key">The cache key.</param>
    /// <param name="value">The value to cache.</param>
    public void Set(TKey key, TValue value) {
        lock (m_Lock) {
            if (m_Cache.TryGetValue(key, out var oldEntry)) {
                DisposeEntry(oldEntry);
            }

            m_Cache[key] = new CacheEntry(value, DateTimeOffset.UtcNow);
        }
    }

    /// <summary>
    /// Attempts to get a value from the cache, and if not found or expired, uses the factory function
    /// to create the value, caches it, and returns it.
    /// </summary>
    /// <param name="key">The cache key.</param>
    /// <param name="valueFactory">A function to create the value if not cached or expired.</param>
    /// <returns>The cached or newly created value.</returns>
    public TValue GetOrAdd(TKey key, Func<TKey, TValue> valueFactory) {
        if (valueFactory == null) {
            throw new ArgumentNullException(nameof(valueFactory));
        }

        lock (m_Lock) {
            if (m_Cache.TryGetValue(key, out var entry)) {
                if (!IsExpired(entry)) {
                    return entry.Value;
                }

                DisposeEntry(entry);
            }

            var value = valueFactory(key);
            m_Cache[key] = new CacheEntry(value, DateTimeOffset.UtcNow);
            return value;
        }
    }

    /// <summary>
    /// Removes a specific item from the cache.
    /// </summary>
    /// <param name="key">The cache key to remove.</param>
    /// <returns><c>true</c> if the item was found and removed; otherwise, <c>false</c>.</returns>
    public bool Evict(TKey key) {
        lock (m_Lock) {
            if (m_Cache.Remove(key, out var entry)) {
                DisposeEntry(entry);
                return true;
            }

            return false;
        }
    }

    /// <summary>
    /// Removes multiple items from the cache.
    /// </summary>
    /// <param name="keys">The cache keys to remove.</param>
    /// <returns>The number of items that were removed.</returns>
    public int Evict(IEnumerable<TKey> keys) {
        if (keys == null) {
            throw new ArgumentNullException(nameof(keys));
        }

        lock (m_Lock) {
            var count = 0;
            foreach (var key in keys) {
                if (m_Cache.Remove(key, out var entry)) {
                    DisposeEntry(entry);
                    count++;
                }
            }

            return count;
        }
    }

    /// <summary>
    /// Removes all items from the cache, disposing of any IDisposable values.
    /// </summary>
    public void Clear() {
        lock (m_Lock) {
            foreach (var cacheValue in m_Cache.Values) {
                DisposeEntry(cacheValue);
            }

            m_Cache.Clear();
        }
    }

    /// <summary>
    /// Removes all expired items from the cache.
    /// This is done automatically during access operations, but can be called manually for proactive cleanup.
    /// </summary>
    /// <returns>The number of expired items that were removed.</returns>
    public int EvictExpired() {
        lock (m_Lock) {
            var expiredEntries = m_Cache
                .Where(kvp => IsExpired(kvp.Value))
                .ToList();

            foreach (var (key, entry) in expiredEntries) {
                m_Cache.Remove(key);
                DisposeEntry(entry);
            }

            return expiredEntries.Count;
        }
    }

    /// <summary>
    /// Checks if the cache contains a non-expired entry for the specified key.
    /// </summary>
    /// <param name="key">The cache key to check.</param>
    /// <returns><c>true</c> if the cache contains a non-expired entry for the key; otherwise, <c>false</c>.</returns>
    public bool ContainsKey(TKey key) {
        lock (m_Lock) {
            if (m_Cache.TryGetValue(key, out var entry)) {
                if (IsExpired(entry)) {
                    m_Cache.Remove(key);
                    DisposeEntry(entry);
                    return false;
                }

                return true;
            }

            return false;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool IsExpired(CacheEntry entry) => DateTimeOffset.UtcNow - entry.Timestamp > m_TimeToLive;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void DisposeEntry(CacheEntry entry) {
        if (entry.Value is IDisposable disposable) {
            disposable.Dispose();
        }
    }

    private readonly record struct CacheEntry(TValue Value, DateTimeOffset Timestamp);
}
