using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace Vecerdi.Extensions.UnityCore.Caching;

/// <summary>
/// A simple in-memory cache for a single value with automatic time-based eviction.
/// Thread-safe and optimized for scenarios where only one cached item is needed.
/// Eviction is performed lazily during access operations, not via background timers.
/// </summary>
/// <typeparam name="TValue">The type of the cached value.</typeparam>
public sealed class SingleValueCache<TValue>(TimeSpan timeToLive) {
    private CacheEntry? m_Entry;
    private readonly TimeSpan m_TimeToLive = timeToLive > TimeSpan.Zero ? timeToLive : throw new ArgumentOutOfRangeException(nameof(timeToLive), "Time-to-live must be greater than zero.");
    private readonly object m_Lock = new();

    /// <summary>
    /// Gets whether the cache currently contains a non-expired value.
    /// </summary>
    public bool HasValue {
        get {
            lock (m_Lock) {
                if (m_Entry is not { } entry) return false;
                if (IsExpired(entry)) {
                    DisposeEntry(entry);
                    m_Entry = null;
                    return false;
                }

                return true;
            }
        }
    }

    /// <summary>
    /// Attempts to get the cached value.
    /// </summary>
    /// <param name="value">The cached value if found and not expired, otherwise the default value.</param>
    /// <returns><c>true</c> if a non-expired value was found; otherwise, <c>false</c>.</returns>
    public bool TryGetValue([MaybeNullWhen(false)] out TValue value) {
        lock (m_Lock) {
            if (m_Entry is not { } entry) {
                value = default;
                return false;
            }

            if (IsExpired(entry)) {
                DisposeEntry(entry);
                m_Entry = null;
                value = default;
                return false;
            }

            value = entry.Value;
            return true;
        }
    }

    /// <summary>
    /// Gets the cached value, or returns the default value if not found or expired.
    /// </summary>
    /// <returns>The cached value if found and not expired, otherwise the default value.</returns>
    public TValue? GetValueOrDefault() {
        TryGetValue(out var value);
        return value;
    }

    /// <summary>
    /// Sets or updates the cached value with the current timestamp.
    /// </summary>
    /// <param name="value">The value to cache.</param>
    public void Set(TValue value) {
        lock (m_Lock) {
            if (m_Entry is { } oldEntry) {
                DisposeEntry(oldEntry);
            }

            m_Entry = new CacheEntry(value, DateTimeOffset.UtcNow);
        }
    }

    /// <summary>
    /// Attempts to get the cached value, and if not found or expired, uses the factory function
    /// to create the value, caches it, and returns it.
    /// </summary>
    /// <param name="valueFactory">A function to create the value if not cached or expired.</param>
    /// <returns>The cached or newly created value.</returns>
    public TValue GetOrSet(Func<TValue> valueFactory) {
        if (valueFactory == null) {
            throw new ArgumentNullException(nameof(valueFactory));
        }

        lock (m_Lock) {
            if (m_Entry is { } entry && !IsExpired(entry)) {
                return entry.Value;
            }

            if (m_Entry is { } oldEntry) {
                DisposeEntry(oldEntry);
            }

            var value = valueFactory();
            m_Entry = new CacheEntry(value, DateTimeOffset.UtcNow);
            return value;
        }
    }

    /// <summary>
    /// Attempts to get the cached value, and if not found or expired, uses the async factory function
    /// to create the value, caches it, and returns it.
    /// </summary>
    /// <param name="valueFactory">An async function to create the value if not cached or expired.</param>
    /// <returns>The cached or newly created value.</returns>
    public async UniTask<TValue> GetOrSetAsync(Func<UniTask<TValue>> valueFactory) {
        if (valueFactory == null) {
            throw new ArgumentNullException(nameof(valueFactory));
        }

        // Fast path: check cache without async
        lock (m_Lock) {
            if (m_Entry is { } entry && !IsExpired(entry)) {
                return entry.Value;
            }
        }

        // Slow path: call factory (outside lock to allow async operations)
        var value = await valueFactory();

        lock (m_Lock) {
            if (m_Entry is { } oldEntry) {
                DisposeEntry(oldEntry);
            }

            m_Entry = new CacheEntry(value, DateTimeOffset.UtcNow);
            return value;
        }
    }

    /// <summary>
    /// Clears the cached value.
    /// </summary>
    public void Clear() {
        lock (m_Lock) {
            if (m_Entry is { } entry) {
                DisposeEntry(entry);
            }

            m_Entry = null;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private bool IsExpired(CacheEntry entry) => DateTimeOffset.UtcNow - entry.Timestamp > m_TimeToLive;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void DisposeEntry(CacheEntry entry) {
        if (entry.Value is IDisposable disposable) {
            disposable.Dispose();
            Debug.Log($"Disposed cached value of type {typeof(TValue)}.");
        }
    }

    private readonly record struct CacheEntry(TValue Value, DateTimeOffset Timestamp);
}
