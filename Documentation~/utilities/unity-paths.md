---
title: Unity paths
description: UnityPaths -- Unity's main-thread-only application paths captured at startup and exposed as statics that background threads can read freely.
order: 9
tags: [utilities, threading]
sources:
  - Utilities/UnityPaths.cs
---

# Unity paths

`Application.persistentDataPath` and its siblings can only be called from the Unity main
thread. That constraint is easy to respect in a `MonoBehaviour` and easy to violate everywhere
else: a service that runs on the thread pool, a serializer materializing a model type, or —
the worst case — a static field initializer. When the first touch of a type happens off the
main thread, the field initializer throws inside the type initializer, and the resulting
`TypeInitializationException` permanently poisons the type for the rest of the session; every
later use rethrows, even from the main thread.

`UnityPaths` (in `Vecerdi.Extensions.UnityCore.Utilities`) removes the constraint by capturing
the paths on the main thread before user code runs — `SubsystemRegistration` at runtime, domain
reload (`InitializeOnLoadMethod`) in the editor — and exposing them as plain static properties:

```csharp
using Vecerdi.Extensions.UnityCore.Utilities;

// Safe from any thread, including static field initializers on background threads:
private static readonly string s_CacheDirectory = Path.Combine(UnityPaths.PersistentDataPath, "SubtitleCache");
```

## Properties

| Property | Mirrors |
|---|---|
| `PersistentDataPath` | `Application.persistentDataPath` |
| `StreamingAssetsPath` | `Application.streamingAssetsPath` |
| `TemporaryCachePath` | `Application.temporaryCachePath` |
| `DataPath` | `Application.dataPath` |
| `ConsoleLogPath` | `Application.consoleLogPath` |

The values are snapshots taken at startup; for these paths that is a distinction without a
difference, since none of them changes during a session.

## First-touch fallback

If a property is read before either startup hook has run — batch-mode tooling with an unusual
initialization order is the realistic case — the getter falls back to calling the `Application`
API directly. On the main thread that succeeds and caches the value; on a background thread it
throws `InvalidOperationException` with an actionable message ("access it once from the main
thread first") instead of Unity's bare thread-affinity error. In normal play mode and editor
sessions the hooks always run first and the fallback never fires.

Prefer `UnityPaths` over `Application` for any path read outside a guaranteed main-thread
context — and always in static field initializers, where the caller has no control over which
thread triggers the type initializer.
