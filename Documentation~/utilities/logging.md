---
title: Static loggers
description: Loggers -- ILoggers for static and engine-free code, which forward to the host's factory or a platform fallback and keep early entries until one exists.
order: 6
tags: [utilities, logging]
sources:
  - Core/Logging/Loggers.cs
  - Core/Logging/LoggerHub.cs
  - Tests/Logging/LoggerHubTests.cs
---

# Static loggers

`Loggers` (in `Vecerdi.Extensions.UnityCore.Logging`) hands out `ILogger`s to code that has no
container to get one from: static classes, engine-free libraries, anything that runs before the
container is built. It lives in the engine-free `Vecerdi.Extensions.Core` assembly and depends
only on `Microsoft.Extensions.Logging.Abstractions`, so it is how the package's own engine-free
code writes output — `DelayedCall` and `ThrottledCall` report a throwing action through it.

```csharp
using Microsoft.Extensions.Logging;
using Vecerdi.Extensions.UnityCore.Logging;

private static readonly ILogger s_Logger = Loggers.For<SubtitleParser>();

s_Logger.LogWarning("Skipped cue {Index}: the end time precedes the start time", index);
```

A logger obtained here can be kept in a static field. It does not hold a destination; each time
it is used it forwards to whatever is current.

## Where entries go

| When | Entries go to |
|---|---|
| The host has called `Loggers.Initialize(factory)` | That factory |
| Otherwise, the platform has called `Loggers.SetFallback(provider)` | The fallback the provider builds |
| Neither yet | A buffer, written out in order as soon as either arrives |

The third row is what makes it safe to log early. Which piece of startup code runs first is
often not defined — in Unity, two `SubsystemRegistration` hooks have no order between them — so
code that logs at startup cannot count on a destination having been installed. Entries written
before then are kept and replayed.

The buffer is deliberately small: the first 256 entries at `Information` and above, kept as
their formatted text plus the exception (not the structured state, which may not outlive the
call). Anything beyond that is counted, and a warning after the replay says how many entries
were dropped. In a process where nothing ever installs a destination, the buffer simply stays
at its cap.

## Installing the destinations

| Member | Who calls it | What it does |
|---|---|---|
| `Initialize(ILoggerFactory?)` | The host, once its container is built; with `null` on teardown | Routes every logger to the factory, or back to the fallback |
| `SetFallback(Func<ILoggerFactory>?)` | The platform, as early as it can | Sets where loggers write while there is no host factory |

The fallback provider is called once, the first time a fallback is actually needed, so a session
in which the host's factory arrives first never builds it. Installing the same provider again
changes nothing. A factory that was disposed without `Initialize(null)` being called is noticed
on its next use and dropped in favour of the fallback.

In a Unity project you rarely call either yourself:
[Vecerdi.Extensions.Logging](https://github.com/TeodorVecerdi/Vecerdi.Extensions.Logging)
installs the Unity console as the fallback when the editor or player starts, and its
`UnityLoggers` class is this one under another name, with that fallback guaranteed. An
engine-free process calls `Initialize` with its own factory.

## Other members

| Member | Description |
|---|---|
| `For<T>()` | A logger whose category is `T`'s full name, as `ILogger<T>` would name it |
| `For(string categoryName)` | A logger for an explicit category |
| `CategoryName(Type)` | That naming rule: full name, generic arity and arguments stripped, nested types joined with dots |
