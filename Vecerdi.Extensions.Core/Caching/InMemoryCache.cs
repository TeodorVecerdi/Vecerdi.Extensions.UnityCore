using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace Vecerdi.Extensions.UnityCore.Caching;

/// <summary>
/// Caches values by key, each for a fixed time after it was last set. Thread-safe. Nothing runs in the background:
/// an entry that has outlived its time-to-live is dropped when it is next looked up, and writing sweeps the whole
/// cache at most once per time-to-live, so entries nobody asks for again don't pile up.
/// </summary>
/// <remarks>
/// The cache does not own its values: it never disposes one. To release what a dropped value holds, pass
/// <c>onEvicted</c>, and keep in mind that a caller may still be using a value it read just before.
/// </remarks>
/// <typeparam name="TKey">The type of the cache key.</typeparam>
/// <typeparam name="TValue">The type of the cached value.</typeparam>
public sealed class InMemoryCache<TKey, TValue> where TKey : notnull {
    private readonly Dictionary<TKey, CacheEntry> m_Cache;
    private readonly long m_TimeToLive;
    private readonly Action<TKey, TValue>? m_OnEvicted;
    private readonly Func<long> m_Now;
    private readonly object m_Lock = new();
    private readonly List<TKey> m_ExpiredKeys = [];
    private long m_LastSweep;

    /// <param name="timeToLive">How long an entry stays cached after it is set. Must be greater than zero.</param>
    /// <param name="comparer">How keys are compared; the key type's own equality when null.</param>
    /// <param name="onEvicted">
    /// Called with each entry the cache drops: one that expired, was replaced, evicted or cleared. Called outside the
    /// cache's lock, on the thread whose call dropped the entry.
    /// </param>
    public InMemoryCache(TimeSpan timeToLive, IEqualityComparer<TKey>? comparer = null, Action<TKey, TValue>? onEvicted = null)
        : this(timeToLive, comparer, onEvicted, CacheClock.Now) { }

    /// <summary>For tests: with the clock to read, in <see cref="Stopwatch"/> ticks.</summary>
    internal InMemoryCache(TimeSpan timeToLive, IEqualityComparer<TKey>? comparer, Action<TKey, TValue>? onEvicted, Func<long> now) {
        m_TimeToLive = CacheClock.ToTicks(timeToLive);
        m_Cache = new Dictionary<TKey, CacheEntry>(comparer);
        m_OnEvicted = onEvicted;
        m_Now = now;
        m_LastSweep = now();
    }

    /// <summary>The number of entries held, including expired ones that have not been dropped yet.</summary>
    public int Count {
        get {
            lock (m_Lock) {
                return m_Cache.Count;
            }
        }
    }

    /// <summary>Gets the value cached for <paramref name="key"/>, if there is one that has not expired.</summary>
    public bool TryGetValue(TKey key, [MaybeNullWhen(false)] out TValue value) {
        List<KeyValuePair<TKey, TValue>>? removed = null;
        bool found;
        lock (m_Lock) {
            found = TryGetFresh(key, out value, ref removed);
        }

        Notify(removed);
        return found;
    }

    /// <summary>The value cached for <paramref name="key"/>, or the default value when there is none that has not expired.</summary>
    public TValue? GetValueOrDefault(TKey key) {
        TryGetValue(key, out var value);
        return value;
    }

    /// <summary>Whether a value is cached for <paramref name="key"/> and has not expired.</summary>
    public bool ContainsKey(TKey key) => TryGetValue(key, out _);

    /// <summary>Caches <paramref name="value"/> for <paramref name="key"/>, starting its time-to-live now.</summary>
    public void Set(TKey key, TValue value) {
        List<KeyValuePair<TKey, TValue>>? removed = null;
        lock (m_Lock) {
            Store(key, value, ref removed);
        }

        Notify(removed);
    }

    /// <summary>
    /// The value cached for <paramref name="key"/>; when there is none, the one <paramref name="valueFactory"/>
    /// makes, which is cached.
    /// </summary>
    /// <remarks>The factory runs inside the cache's lock, so it runs once per miss and holds up every other caller while it does.</remarks>
    public TValue GetOrAdd(TKey key, Func<TKey, TValue> valueFactory) {
        ArgumentNullException.ThrowIfNull(valueFactory);

        List<KeyValuePair<TKey, TValue>>? removed = null;
        TValue? value;
        try {
            lock (m_Lock) {
                if (!TryGetFresh(key, out value, ref removed)) {
                    value = valueFactory(key);
                    Store(key, value, ref removed);
                }
            }
        } finally {
            // Also when the factory throws: an expired entry has been removed by then, and its value is owed the callback.
            Notify(removed);
        }

        return value;
    }

    /// <summary>Drops the entry for <paramref name="key"/>. Returns whether there was one.</summary>
    public bool Evict(TKey key) {
        List<KeyValuePair<TKey, TValue>>? removed = null;
        bool found;
        lock (m_Lock) {
            found = Remove(key, ref removed);
        }

        Notify(removed);
        return found;
    }

    /// <summary>Drops the entries for <paramref name="keys"/>. Returns how many there were.</summary>
    public int Evict(IEnumerable<TKey> keys) {
        ArgumentNullException.ThrowIfNull(keys);

        List<KeyValuePair<TKey, TValue>>? removed = null;
        var count = 0;
        lock (m_Lock) {
            foreach (var key in keys) {
                if (Remove(key, ref removed)) {
                    count++;
                }
            }
        }

        Notify(removed);
        return count;
    }

    /// <summary>Drops every entry.</summary>
    public void Clear() {
        List<KeyValuePair<TKey, TValue>>? removed = null;
        lock (m_Lock) {
            if (m_OnEvicted is not null && m_Cache.Count > 0) {
                removed = new List<KeyValuePair<TKey, TValue>>(m_Cache.Count);
                foreach (var (key, entry) in m_Cache) {
                    removed.Add(new KeyValuePair<TKey, TValue>(key, entry.Value));
                }
            }

            m_Cache.Clear();
        }

        Notify(removed);
    }

    /// <summary>
    /// Drops every expired entry now. Writing to the cache already does this once per time-to-live; call it to free
    /// memory sooner, or for a cache that is only read. Returns how many entries were dropped.
    /// </summary>
    public int EvictExpired() {
        List<KeyValuePair<TKey, TValue>>? removed = null;
        int count;
        lock (m_Lock) {
            count = Sweep(m_Now(), ref removed);
        }

        Notify(removed);
        return count;
    }

    /// <summary>Under the lock: the fresh value for a key. An entry that has expired is taken out.</summary>
    private bool TryGetFresh(TKey key, [MaybeNullWhen(false)] out TValue value, ref List<KeyValuePair<TKey, TValue>>? removed) {
        if (m_Cache.TryGetValue(key, out var entry)) {
            if (m_Now() - entry.SetAt <= m_TimeToLive) {
                value = entry.Value;
                return true;
            }

            Remove(key, ref removed);
        }

        value = default;
        return false;
    }

    private void Store(TKey key, TValue value, ref List<KeyValuePair<TKey, TValue>>? removed) {
        var now = m_Now();
        if (now - m_LastSweep > m_TimeToLive) {
            Sweep(now, ref removed);
        }

        Remove(key, ref removed);
        m_Cache[key] = new CacheEntry(value, now);
    }

    private int Sweep(long now, ref List<KeyValuePair<TKey, TValue>>? removed) {
        m_LastSweep = now;
        foreach (var (key, entry) in m_Cache) {
            if (now - entry.SetAt > m_TimeToLive) {
                m_ExpiredKeys.Add(key);
            }
        }

        var count = m_ExpiredKeys.Count;
        foreach (var key in m_ExpiredKeys) {
            Remove(key, ref removed);
        }

        m_ExpiredKeys.Clear();
        return count;
    }

    private bool Remove(TKey key, ref List<KeyValuePair<TKey, TValue>>? removed) {
        if (!m_Cache.Remove(key, out var entry)) {
            return false;
        }

        if (m_OnEvicted is not null) {
            (removed ??= []).Add(new KeyValuePair<TKey, TValue>(key, entry.Value));
        }

        return true;
    }

    /// <summary>Outside the lock, so that the callback can use the cache.</summary>
    private void Notify(List<KeyValuePair<TKey, TValue>>? removed) {
        if (removed is null) {
            return;
        }

        foreach (var (key, value) in removed) {
            m_OnEvicted!(key, value);
        }
    }

    private readonly struct CacheEntry(TValue value, long setAt) {
        public TValue Value { get; } = value;
        public long SetAt { get; } = setAt;
    }
}
