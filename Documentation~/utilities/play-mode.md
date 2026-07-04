---
title: Play mode
description: PlayModeManager and PlayModeTransient — editor-only cleanup of static state that survives play mode when domain reload is disabled.
order: 7
tags: [utilities, editor]
sources:
  - PlayMode/
---

# Play mode

With **Enter Play Mode Options** set to skip domain reload, Unity no longer resets static state
between play sessions: static fields keep their values, event subscriptions persist, and a
service locator set during one session leaks into the next. `PlayModeManager` is the package's
answer — an editor-only registry of cleanup actions that run at play-mode transitions — and
`PlayModeTransient<T>` builds on it to wrap a single static value that resets itself
automatically. Both live in `Vecerdi.Extensions.UnityCore.PlayMode`.

## Registering cleanup actions

`PlayModeManager` exposes two registration methods, both static:

```csharp
using Vecerdi.Extensions.UnityCore.PlayMode;

internal static class ServiceConfiguration {
    static ServiceConfiguration() {
        PlayModeManager.RegisterExitPlayModeAction("MediaVault.App: ServiceConfiguration", () => {
            UnityLoggerFactory.Initialize(null);
        });
    }
}
```

| Member | Description |
|---|---|
| `RegisterExitPlayModeAction(owner, action)` | Runs the action when the editor finishes exiting play mode |
| `RegisterEnterPlayModeAction(owner, action)` | Runs the action when the editor begins entering play mode |

`owner` is a diagnostic name — conventionally the registering class — that appears in warning
and error logs. Registrations are deduplicated by the *(owner, delegate)* pair: registering the
exact same owner string with the exact same delegate twice is rejected with a
`Debug.LogWarning`, while the same owner with a different delegate registers both. There is no
unregister API; a registered action runs at every matching transition for the lifetime of the
editor domain, so the natural registration site is a static constructor or an
`[InitializeOnLoadMethod]` — somewhere that runs once per domain load.

The timing is precise, and slightly asymmetric:

- **Exit actions** run on `PlayModeStateChange.EnteredEditMode` — after play mode has fully
  shut down and the editor is back in edit mode.
- **Enter actions** run on `PlayModeStateChange.ExitingEditMode` — when the user presses Play,
  before the switch to play mode happens, while scripts are still executing in edit mode.

Each action is invoked inside its own try/catch: one throwing action never prevents the others
from running. Exceptions are collected and reported at the end as a single `Debug.LogError`
listing each failing owner and its exception message.

## No-ops outside the editor

In a player build, `PlayModeManager` compiles to a stub whose methods carry
`[Conditional("UNITY_EDITOR")]`. Since `UNITY_EDITOR` is never defined in a player, every call
site — including its argument expressions, such as a lambda allocation — is removed by the
compiler entirely. Production code can therefore register cleanup actions unconditionally, with
no `#if UNITY_EDITOR` guards and zero runtime cost in builds. That is exactly how MediaVault.App
uses it: `ServiceConfiguration.cs` resets the logger factory, `Content/ThemeInitializer.cs`
unsubscribes a static theme-changed handler, and
`Input/Extensions/InputServiceCollectionExtensions.cs` registers
`KeyboardShortcuts.ResetProvider` so the [static shortcuts locator](keyboard-shortcuts.md)
doesn't carry a destroyed provider into the next play session.

## PlayModeTransient

`PlayModeTransient<T>` wraps a value that should not survive play mode: it registers its own
reset with `RegisterExitPlayModeAction` at construction, using its `instanceDescription` (or a
default of `PlayModeTransient<TypeName>`) as the owner. Store one in a static field instead of
storing the raw value, and the leak fixes itself.

There are two constructor shapes. The first takes an initializer function, runs it immediately
to produce the initial value, and re-runs it to produce a fresh value on every play-mode exit:

```csharp
using Vecerdi.Extensions.UnityCore.PlayMode;

private static readonly PlayModeTransient<Dictionary<string, Sprite>> s_IconCache
    = new(() => new Dictionary<string, Sprite>(), "IconCache");
```

The second takes an initial value plus a reset action that receives the current value on
play-mode exit — for values that are cleaned in place rather than replaced:

```csharp
private static readonly PlayModeTransient<List<int>> s_ActiveIds
    = new([], static ids => ids.Clear(), "ActiveIds");
```

In both shapes, if the current value implements `IDisposable` it is disposed first, before the
reset action or the re-initialization runs. Every step — initialization, disposal, reset —
catches and logs its own exceptions rather than letting them escape into the play-mode
transition.

`Value` is a get/set property, and an implicit conversion to `T` lets a transient stand in for
its value at most call sites:

```csharp
Dictionary<string, Sprite> cache = s_IconCache; // implicit conversion
```

> [!NOTE]
> In a player build the registration call compiles away, so a `PlayModeTransient<T>` is just a
> value wrapper there: the initializer still runs once at construction, and the value is never
> reset. The class itself is not editor-only, which is what allows it to sit in runtime code.

> [!WARNING]
> With the reset-action shape, the value is disposed (if disposable) *before* the reset action
> receives it, and `Value` still refers to that same object afterwards — the reset action is
> expected to clean the value in place, not to observe a live disposable. Use the initializer
> shape when the value must be replaced with a fresh instance.

## See also

- [Keyboard shortcuts](keyboard-shortcuts.md) — the static locator whose `ResetProvider` is a
  canonical exit-play-mode registration.
