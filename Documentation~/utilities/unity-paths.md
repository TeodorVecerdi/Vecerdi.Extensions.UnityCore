---
title: Unity paths
description: UnityPaths, the Application path properties read once on the main thread so that any thread can use them.
order: 8
tags: [utilities, threading]
sources:
  - Vecerdi.Extensions.UnityCore/Utilities/UnityPaths.cs
---

# Unity paths

`UnityPaths` has the same paths as `Application.persistentDataPath` and the related
`Application` properties, as static properties that any thread can read. The `Application`
properties can only be read on the main thread. Use `UnityPaths` in code that may run on another
thread, and in static field initializers, which run on whichever thread uses the class first.

It is in the `Vecerdi.Extensions.UnityCore.Utilities` namespace.

```csharp
using System.IO;
using System.Threading;
using Cysharp.Threading.Tasks;
using Vecerdi.Extensions.UnityCore.Utilities;

public static class SaveFiles {
    private static readonly string s_Directory = Path.Combine(UnityPaths.PersistentDataPath, "Saves");

    public static async UniTask WriteAsync(string name, byte[] data, CancellationToken cancellationToken) {
        await UniTask.SwitchToThreadPool();
        Directory.CreateDirectory(s_Directory);
        await File.WriteAllBytesAsync(Path.Combine(s_Directory, name), data, cancellationToken);
    }
}
```

## Properties

| Property | Value of |
|---|---|
| `PersistentDataPath` | `Application.persistentDataPath` |
| `StreamingAssetsPath` | `Application.streamingAssetsPath` |
| `TemporaryCachePath` | `Application.temporaryCachePath` |
| `DataPath` | `Application.dataPath` |
| `ConsoleLogPath` | `Application.consoleLogPath` |

## When the paths are read

`UnityPaths` reads all five paths on the main thread at startup, and there is nothing to call:

- In a player and in play mode, during `RuntimeInitializeLoadType.SubsystemRegistration`.
- In the editor, also after every domain reload, so the paths are available in edit mode.

If a property is read before that has happened, the property reads the path from `Application`
at that moment. On the main thread this works. On any other thread it throws
`InvalidOperationException`, with the original `UnityException` as the inner exception. Reading
the property once from the main thread fixes it.

> [!WARNING]
> An exception thrown in a static field initializer leaves the class unusable for the rest of
> the session: every later use throws `TypeInitializationException`. This is what happens when
> a static field initializer reads an `Application` path and the class is first used on a
> background thread.
