using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace Vecerdi.Extensions.UnityCore.Logging;

/// <summary>
/// What <see cref="Loggers"/> is made of, as an instance so that tests get one of their own. Hands out loggers that
/// forward to the current target: the host's factory when there is one, else the platform's fallback. With neither,
/// entries are kept (the first <see cref="BufferCapacity"/> of them, at <see cref="BufferMinimumLevel"/> and above)
/// and written out when a target arrives.
/// </summary>
internal sealed class LoggerHub {
    internal const int BufferCapacity = 256;
    internal const LogLevel BufferMinimumLevel = LogLevel.Information;
    internal const string OwnCategory = "Vecerdi.Extensions.UnityCore.Logging.Loggers";

    private readonly ConcurrentDictionary<string, ForwardingLogger> m_Loggers = new();
    private readonly object m_Gate = new();
    private readonly List<BufferedEntry> m_Buffer = [];
    private int m_Dropped;

    private ILoggerFactory? m_Factory;
    private Func<ILoggerFactory>? m_FallbackProvider;
    private ILoggerFactory? m_Fallback;
    private int m_Generation;

    public ILogger For(string categoryName) => m_Loggers.GetOrAdd(categoryName, static (name, hub) => new ForwardingLogger(hub, name), this);

    public void Initialize(ILoggerFactory? factory) {
        lock (m_Gate) {
            m_Factory = factory;
            m_Generation++;
        }

        if (factory is not null) {
            Replay();
        }
    }

    public void SetFallback(Func<ILoggerFactory>? provider) {
        lock (m_Gate) {
            // Installing the same provider again (every entry into play mode does) changes nothing.
            if (ReferenceEquals(m_FallbackProvider, provider)) {
                return;
            }

            m_FallbackProvider = provider;
            m_Fallback = null;
            m_Generation++;
        }

        if (provider is not null) {
            Replay();
        }
    }

    private bool HasTarget => m_Factory is not null || m_FallbackProvider is not null;

    /// <summary>The logger to write to right now, or null when entries have to wait.</summary>
    private ILogger? Resolve(string categoryName) {
        ILoggerFactory? factory;
        lock (m_Gate) {
            factory = m_Factory;
        }

        if (factory is not null) {
            try {
                return factory.CreateLogger(categoryName);
            } catch (ObjectDisposedException) {
                // The host tore its container down without telling us (or before it could). Behave as if
                // Initialize(null) had been called, so every logger drops back to the fallback.
                lock (m_Gate) {
                    if (ReferenceEquals(m_Factory, factory)) {
                        m_Factory = null;
                        m_Generation++;
                    }
                }
            }
        }

        lock (m_Gate) {
            // Built on first need: a platform's fallback is not free, and most sessions get a host factory first.
            if (m_Fallback is null && m_FallbackProvider is { } provider) {
                m_Fallback = provider();
            }

            return m_Fallback?.CreateLogger(categoryName);
        }
    }

    private void Buffer<TState>(string categoryName, LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) {
        if (logLevel is < BufferMinimumLevel or LogLevel.None) {
            return;
        }

        // The state may not outlive the call (a pooled or mutable object), so only its text is kept.
        var message = formatter(state, exception);
        lock (m_Gate) {
            if (!HasTarget) {
                if (m_Buffer.Count < BufferCapacity) {
                    m_Buffer.Add(new BufferedEntry(categoryName, logLevel, eventId, message, exception));
                } else {
                    // The earliest entries are the ones that explain a bad start; later ones are counted.
                    m_Dropped++;
                }

                return;
            }
        }

        // A target arrived between the logger looking for one and here.
        Resolve(categoryName)?.Log(logLevel, eventId, message, exception, static (text, _) => text);
    }

    private void Replay() {
        BufferedEntry[] entries;
        int dropped;
        lock (m_Gate) {
            if (!HasTarget || m_Buffer.Count == 0 && m_Dropped == 0) {
                return;
            }

            entries = [.. m_Buffer];
            dropped = m_Dropped;
            m_Buffer.Clear();
            m_Dropped = 0;
        }

        foreach (var entry in entries) {
            Resolve(entry.CategoryName)?.Log(entry.LogLevel, entry.EventId, entry.Message, entry.Exception, static (text, _) => text);
        }

        if (dropped > 0) {
            Resolve(OwnCategory)?.LogWarning("{Dropped} log entries written before a logger was available were dropped; the first {Kept} are above.", dropped, entries.Length);
        }
    }

    private readonly struct BufferedEntry(string categoryName, LogLevel logLevel, EventId eventId, string message, Exception? exception) {
        public string CategoryName { get; } = categoryName;
        public LogLevel LogLevel { get; } = logLevel;
        public EventId EventId { get; } = eventId;
        public string Message { get; } = message;
        public Exception? Exception { get; } = exception;
    }

    /// <summary>Looks its target up again whenever the hub's targets have changed since it last looked.</summary>
    private sealed class ForwardingLogger(LoggerHub hub, string categoryName) : ILogger {
        private ILogger? m_Target;
        private int m_TargetGeneration = -1;

        private ILogger? Target {
            get {
                var generation = Volatile.Read(ref hub.m_Generation);
                if (m_TargetGeneration != generation) {
                    m_Target = hub.Resolve(categoryName);
                    m_TargetGeneration = generation;
                }

                return m_Target;
            }
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => Target?.BeginScope(state);

        public bool IsEnabled(LogLevel logLevel) => Target?.IsEnabled(logLevel) ?? logLevel is >= BufferMinimumLevel and not LogLevel.None;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) {
            if (Target is { } target) {
                target.Log(logLevel, eventId, state, exception, formatter);
            } else {
                hub.Buffer(categoryName, logLevel, eventId, state, exception, formatter);
            }
        }
    }
}
