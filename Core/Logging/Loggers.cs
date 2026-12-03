using Microsoft.Extensions.Logging;

namespace Vecerdi.Extensions.UnityCore.Logging;

/// <summary>
/// Loggers for code that has no container to get one from: static classes, engine-free libraries, and anything that
/// runs before the container is built. A logger obtained here can be kept in a static field: it forwards to whatever
/// is current each time it is used.
/// <list type="bullet">
/// <item>The host's factory, once <see cref="Initialize"/> has handed one over.</item>
/// <item>Else the platform's fallback, from <see cref="SetFallback"/> (in Unity, the console).</item>
/// <item>Else nowhere yet: entries are kept, and written out in order when either of the above arrives. This is what
/// makes it safe to log before the platform has had its turn to install a fallback. Only the first few hundred
/// entries at Information and above are kept, as text; a warning says how many were dropped.</item>
/// </list>
/// </summary>
public static class Loggers {
    private static readonly LoggerHub s_Hub = new();

    /// <summary>A logger whose category is <typeparamref name="T"/>'s full name, as <c>ILogger&lt;T&gt;</c> would name it.</summary>
    public static ILogger<T> For<T>() => new TypedLogger<T>(For(CategoryName(typeof(T))));

    /// <summary>
    /// A logger whose category is <paramref name="type"/>'s full name, as <see cref="For{T}"/> would name it. For a
    /// type that cannot be a type argument, such as a static class: <c>Loggers.For(typeof(MyStaticClass))</c>.
    /// </summary>
    public static ILogger For(Type type) => For(CategoryName(type));

    /// <summary>A logger for an explicit category.</summary>
    public static ILogger For(string categoryName) => s_Hub.For(categoryName);

    /// <summary>
    /// Routes all loggers to <paramref name="factory"/>, or back to the fallback when <c>null</c> (when the host shuts
    /// down). A factory that has been disposed without this being called is noticed and dropped.
    /// </summary>
    public static void Initialize(ILoggerFactory? factory) => s_Hub.Initialize(factory);

    /// <summary>
    /// Sets where loggers write while there is no host factory. The platform calls this as early as it can; the
    /// provider is called once, the first time a fallback is needed. The factory stays the provider's: replacing
    /// the provider does not dispose the factory the previous one returned.
    /// </summary>
    public static void SetFallback(Func<ILoggerFactory>? provider) => s_Hub.SetFallback(provider);

    /// <summary>Names a category as <c>Logger&lt;T&gt;</c> does: full name, generic arity and arguments stripped, nested types joined with dots.</summary>
    public static string CategoryName(Type type) {
        ArgumentNullException.ThrowIfNull(type);

        var name = type.FullName ?? type.Name;

        // A constructed generic type's full name ends with its arguments in brackets.
        var arguments = name.IndexOf('[');
        if (arguments >= 0) {
            name = name[..arguments];
        }

        if (name.Contains('`')) {
            // Drop each arity marker ("`1") and keep what follows it: the name of a type nested in a generic one.
            var builder = new StringBuilder(name.Length);
            for (var i = 0; i < name.Length; i++) {
                if (name[i] != '`') {
                    builder.Append(name[i]);
                    continue;
                }

                while (i + 1 < name.Length && char.IsDigit(name[i + 1])) {
                    i++;
                }
            }

            name = builder.ToString();
        }

        return name.Replace('+', '.');
    }

    private sealed class TypedLogger<T>(ILogger logger) : ILogger<T> {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => logger.BeginScope(state);
        public bool IsEnabled(LogLevel logLevel) => logger.IsEnabled(logLevel);
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) => logger.Log(logLevel, eventId, state, exception, formatter);
    }
}
