---
title: Static loggers
description: Loggers, which gives an ILogger to code that has no service container and keeps early entries until a destination is set.
order: 6
tags: [utilities, logging]
sources:
  - Vecerdi.Extensions.Core/Logging/Loggers.cs
  - Vecerdi.Extensions.Core/Logging/LoggerHub.cs
  - Vecerdi.Extensions.UnityCore.Tests/Logging/LoggerHubTests.cs
---

# Static loggers

`Loggers` gives an `ILogger` to code that cannot get one from a service container: static
classes, libraries without engine references, and code that runs before the container is built.
A logger from `Loggers` does not hold a destination. It forwards each entry to the destination
that is set at that moment, so it can be created once and kept in a static field.

It is in the `Vecerdi.Extensions.UnityCore.Logging` namespace, in the `Vecerdi.Extensions.Core`
assembly. `ILogger` and `ILoggerFactory` come from `Microsoft.Extensions.Logging.Abstractions`,
which ships with the Unity editor.

```csharp
using Microsoft.Extensions.Logging;
using Vecerdi.Extensions.UnityCore.Logging;

public static class SaveFileReader {
    private static readonly ILogger s_Logger = Loggers.For(typeof(SaveFileReader));

    public static void Skip(int slot) {
        s_Logger.LogWarning("Skipped save slot {Slot}: the file is empty", slot);
    }
}
```

`For<T>()` cannot take a static class as its type argument. For a static class, pass the type to
`For(Type)` as above. It names the category the same way.

## Members

| Member | Description |
|---|---|
| `For<T>()` | Returns an `ILogger<T>` whose category is `CategoryName(typeof(T))` |
| `For(Type)` | Returns the logger whose category is `CategoryName(type)`. For a type that cannot be a type argument, such as a static class |
| `For(string)` | Returns the logger for a category name. Calls with the same name return the same logger |
| `Initialize(ILoggerFactory?)` | Sets the factory that every logger writes to. `null` removes it |
| `SetFallback(Func<ILoggerFactory>?)` | Sets the factory to use while no factory from `Initialize` is set. `null` removes it |
| `CategoryName(Type)` | Returns the category name for a type: its full name, without generic arity or type arguments, and with `.` between a nested type and its outer type |

## Where entries go

A logger picks its destination each time the destinations change:

| State | Entries go to |
|---|---|
| `Initialize` was called with a factory | That factory |
| No factory, and `SetFallback` was called with a provider | The factory that the provider returns |
| Neither | A buffer |

Nothing in this package calls `Initialize` or `SetFallback`. Until your code calls one of them,
entries stay in the buffer and are not written anywhere.

[Vecerdi.Extensions.Logging](https://github.com/TeodorVecerdi/Vecerdi.Extensions.Logging) is a
separate package with a logging provider for the Unity console. When it is in the project too, it
calls `SetFallback` for you, and entries at `LogLevel.Information` and above go to the console
until you call `Initialize`.

Call `Initialize` with your `ILoggerFactory` when it is ready, and `Initialize(null)` before you
dispose it:

```csharp
using Microsoft.Extensions.Logging;
using Vecerdi.Extensions.UnityCore.Logging;

public static class LoggingSetup {
    public static void Start(ILoggerFactory factory) {
        Loggers.Initialize(factory);
    }

    public static void Stop() {
        Loggers.Initialize(null);
    }
}
```

If the factory is disposed without a call to `Initialize(null)`, the loggers go back to the
fallback the next time the factory throws `ObjectDisposedException` from `CreateLogger`. This
happens when a logger looks up its destination, which is not on every entry, so do not rely on
it.

## The fallback

The fallback is for the time before the factory exists and after it is gone. `SetFallback` takes
a provider and does not call it straight away. The provider is called once, the first time an
entry needs the fallback. If a factory from `Initialize` is in place for the whole session, the
provider is never called. The factory stays yours: `Loggers` never disposes it, also when you
replace the provider.

Passing the same delegate instance again does nothing. Passing a different one discards the
factory that the previous provider returned, without disposing it.

## Entries logged before a destination exists

While there is no factory and no fallback, entries are kept in a buffer. When `Initialize` or
`SetFallback` then provides a destination, the buffered entries are written to it in the order
they were logged, and the buffer is emptied.

- Only entries at `LogLevel.Information` and above are kept. `IsEnabled` returns `false` for
  `Debug` and `Trace` during this time.
- Only the first 256 entries are kept. Later ones are counted and discarded. After the kept
  entries are written, a warning in the category
  `Vecerdi.Extensions.UnityCore.Logging.Loggers` says how many were discarded.
- An entry is kept as its category, level, event id, formatted message and exception. The
  message template and its named values are not kept, so a replayed entry reaches the
  destination as plain text.
- `BeginScope` returns `null`.

The same applies when both the factory and the fallback have been removed: entries wait in the
buffer for the next destination.

## See also

- [Vecerdi.Extensions.Logging](https://github.com/TeodorVecerdi/Vecerdi.Extensions.Logging): a
  provider that writes to the Unity console, and the console as the fallback for `Loggers`.
- [Delayed and throttled calls](../async/delayed-and-throttled-calls.md): `DelayedCall` and
  `ThrottledCall` log through `Loggers` when their action throws.
