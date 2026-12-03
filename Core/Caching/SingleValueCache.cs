using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Threading.Tasks;

namespace Vecerdi.Extensions.UnityCore.Caching;

/// <summary>
/// Caches one value for a fixed time. Thread-safe. Nothing runs in the background: a value that has outlived its
/// time-to-live is dropped the next time the cache is used.
/// </summary>
/// <remarks>
/// The cache does not own its values: it never disposes one. To release what a dropped value holds, pass
/// <c>onEvicted</c>, and keep in mind that a caller may still be using a value it read just before.
/// </remarks>
/// <typeparam name="TValue">The type of the cached value.</typeparam>
public sealed class SingleValueCache<TValue> {
    private readonly long m_TimeToLive;
    private readonly Action<TValue>? m_OnEvicted;
    private readonly Func<long> m_Now;
    private readonly object m_Lock = new();

    private bool m_HasEntry;
    private TValue m_Value = default!;
    private long m_SetAt;

    // The factory call that is under way, if any: callers that miss while it runs wait for it instead of starting
    // their own. m_Version counts the times a value was set or cleared by hand, so a factory that was already running
    // by then does not put its older value back.
    private Task<TValue>? m_Pending;
    private int m_Version;

    /// <param name="timeToLive">How long a value stays cached after it is set. Must be greater than zero.</param>
    /// <param name="onEvicted">
    /// Called with each value the cache drops: one that expired, was replaced, or was cleared. Called outside the
    /// cache's lock, on the thread whose call dropped the value.
    /// </param>
    public SingleValueCache(TimeSpan timeToLive, Action<TValue>? onEvicted = null) : this(timeToLive, onEvicted, CacheClock.Now) { }

    /// <summary>For tests: with the clock to read, in <see cref="Stopwatch"/> ticks.</summary>
    internal SingleValueCache(TimeSpan timeToLive, Action<TValue>? onEvicted, Func<long> now) {
        m_TimeToLive = CacheClock.ToTicks(timeToLive);
        m_OnEvicted = onEvicted;
        m_Now = now;
    }

    /// <summary>Whether a value is cached and has not expired.</summary>
    public bool HasValue => TryGetValue(out _);

    /// <summary>Gets the cached value, if there is one that has not expired.</summary>
    public bool TryGetValue([MaybeNullWhen(false)] out TValue value) {
        Removed removed = default;
        bool found;
        lock (m_Lock) {
            found = IsFresh(ref removed);
            value = found ? m_Value : default;
        }

        Notify(removed);
        return found;
    }

    /// <summary>The cached value, or the default value when there is none that has not expired.</summary>
    public TValue? GetValueOrDefault() {
        TryGetValue(out var value);
        return value;
    }

    /// <summary>Caches <paramref name="value"/>, starting its time-to-live now.</summary>
    public void Set(TValue value) {
        Removed removed = default;
        lock (m_Lock) {
            Store(value, ref removed);
            m_Version++;
        }

        Notify(removed);
    }

    /// <summary>
    /// The cached value; when there is none, the one <paramref name="valueFactory"/> makes, which is cached.
    /// </summary>
    /// <remarks>The factory runs inside the cache's lock, so it runs once per miss and holds up every other caller while it does.</remarks>
    public TValue GetOrSet(Func<TValue> valueFactory) {
        ArgumentNullException.ThrowIfNull(valueFactory);

        Removed removed = default;
        TValue value;
        try {
            lock (m_Lock) {
                if (IsFresh(ref removed)) {
                    return m_Value;
                }

                value = valueFactory();
                Store(value, ref removed);
                m_Version++;
            }
        } finally {
            // Also when the factory throws: an expired value has been removed by then, and is owed the callback.
            Notify(removed);
        }

        return value;
    }

    /// <summary>
    /// The cached value; when there is none, the one <paramref name="valueFactory"/> makes, which is cached.
    /// </summary>
    /// <remarks>
    /// The factory runs once per miss: callers that miss while it is running get its result (or its exception)
    /// instead of running their own. It is called outside the lock, on the thread of the caller that started it. If
    /// the value is set or cleared by hand while the factory runs, its result is still returned to those waiting for
    /// it but is not cached. A hit completes synchronously; await the result once, right away.
    /// </remarks>
    public async ValueTask<TValue> GetOrSetAsync(Func<ValueTask<TValue>> valueFactory) {
        ArgumentNullException.ThrowIfNull(valueFactory);

        Removed removed = default;
        Task<TValue>? pending = null;
        TaskCompletionSource<TValue>? mine = null;
        var hit = false;
        var value = default(TValue)!;
        int version;
        lock (m_Lock) {
            version = m_Version;
            if (IsFresh(ref removed)) {
                hit = true;
                value = m_Value;
            } else if ((pending = m_Pending) is null) {
                // Continuations run asynchronously so that completing the source never runs a waiter's code here.
                mine = new TaskCompletionSource<TValue>(TaskCreationOptions.RunContinuationsAsynchronously);
                m_Pending = mine.Task;
            }
        }

        Notify(removed);
        if (hit) {
            return value;
        }

        if (mine is null) {
            return await pending!.ConfigureAwait(false);
        }

        try {
            value = await valueFactory().ConfigureAwait(false);
        } catch (Exception exception) {
            lock (m_Lock) {
                m_Pending = null;
            }

            mine.SetException(exception);
            // Read it, so that a failure nobody else was waiting for is not reported later as unobserved.
            _ = mine.Task.Exception;
            throw;
        }

        removed = default;
        lock (m_Lock) {
            m_Pending = null;
            if (m_Version == version) {
                Store(value, ref removed);
            }
        }

        Notify(removed);
        mine.SetResult(value);
        return value;
    }

    /// <summary>Drops the cached value.</summary>
    public void Clear() {
        Removed removed = default;
        lock (m_Lock) {
            Take(ref removed);
            m_Version++;
        }

        Notify(removed);
    }

    /// <summary>Under the lock: whether a value is cached and fresh. One that has expired is taken out.</summary>
    private bool IsFresh(ref Removed removed) {
        if (!m_HasEntry) {
            return false;
        }

        if (m_Now() - m_SetAt <= m_TimeToLive) {
            return true;
        }

        Take(ref removed);
        return false;
    }

    private void Store(TValue value, ref Removed removed) {
        Take(ref removed);
        m_HasEntry = true;
        m_Value = value;
        m_SetAt = m_Now();
    }

    private void Take(ref Removed removed) {
        if (!m_HasEntry) {
            return;
        }

        removed = new Removed(m_Value);
        m_HasEntry = false;
        m_Value = default!;
    }

    /// <summary>Outside the lock, so that the callback can use the cache.</summary>
    private void Notify(Removed removed) {
        if (removed.Any) {
            m_OnEvicted?.Invoke(removed.Value);
        }
    }

    private readonly struct Removed(TValue value) {
        public bool Any { get; } = true;
        public TValue Value { get; } = value;
    }
}

/// <summary>The clock the caches measure a time-to-live with: monotonic, so changing the system time moves nothing.</summary>
internal static class CacheClock {
    public static readonly Func<long> Now = Stopwatch.GetTimestamp;

    /// <summary>A time-to-live in <see cref="Stopwatch"/> ticks.</summary>
    public static long ToTicks(TimeSpan timeToLive) {
        if (timeToLive <= TimeSpan.Zero) {
            throw new ArgumentOutOfRangeException(nameof(timeToLive), "Time-to-live must be greater than zero.");
        }

        var ticks = timeToLive.TotalSeconds * Stopwatch.Frequency;
        return ticks >= long.MaxValue ? long.MaxValue : Math.Max(1, (long)ticks);
    }
}
