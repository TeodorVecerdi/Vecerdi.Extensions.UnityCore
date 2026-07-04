---
title: Keyboard shortcuts
description: A provider abstraction for keyboard shortcut handling — subscribing to actions by path, querying modifiers, and layering exclusive or disabled input contexts.
order: 6
tags: [utilities, input]
sources:
  - Input/IKeyboardShortcutsProvider.cs
  - Input/KeyboardModifiers.cs
  - Input/KeyboardShortcuts.cs
  - Input/SimpleKeyboardShortcutsProvider.cs
---

# Keyboard shortcuts

`IKeyboardShortcutsProvider` is a provider abstraction for keyboard shortcut handling built on
top of Unity's Input System: subscribing to actions by path, querying which modifier keys are
held, and temporarily disabling shortcuts for modal UI. It exists so that assemblies which
cannot or should not depend on the host application's DI container still get shortcut access,
through the static [`KeyboardShortcuts`](#the-static-locator) locator. The package ships one
concrete implementation, [`SimpleKeyboardShortcutsProvider`](#simplekeyboardshortcutsprovider),
for applications that don't need a full DI-registered service.

## The provider interface

`IKeyboardShortcutsProvider` lives in `Vecerdi.Extensions.UnityCore.Input`. A consumer never
needs to implement it to use shortcuts — reach for it when you write code that must work no
matter which concrete provider is installed:

```csharp
using Vecerdi.Extensions.UnityCore.Input;

void RegisterShortcuts(IKeyboardShortcutsProvider provider) {
    provider.Subscribe("Player/TogglePlayback", TogglePlayback, priority: 0);
}

void TogglePlayback() {
    // ...
}
```

| Member | Description |
|---|---|
| `IsEnabled` | Gets or sets whether all shortcuts are active; while `false`, no shortcut events are raised |
| `EnabledStateChanged` | An `ISubscribable<bool>` raised with the new state whenever `IsEnabled` changes |
| `Subscribe(actionPath, handler, priority)` | Subscribes a handler to an action path; throws `ArgumentException` if the path isn't found |
| `TrySubscribe(actionPath, handler, priority)` | Same, but returns `false` instead of throwing when the path isn't found |
| `Unsubscribe(actionPath, handler)` / `TryUnsubscribe(...)` | The corresponding removal calls, throwing or returning `false` |
| `IsModifierPressed(modifiers)` | Whether all of the given modifiers are currently held |
| `GetPressedModifiers()` | The full set of currently held modifiers as a `KeyboardModifiers` flags value |
| `IsModifierSupported(modifier)` | Whether this provider can query the given modifier at all |
| `DisableAction(actionPath)` / `EnableAction(actionPath)` | Manually disable or re-enable one action |
| `IsActionEnabled(actionPath)` | Whether an action is currently enabled |
| `PushExclusiveContext(contextName, allowedActions)` | Disables every action except the ones listed; returns an `IDisposable` that pops the context |
| `PushDisabledContext(contextName, disabledActions)` | Disables only the listed actions; returns an `IDisposable` that pops the context |

Action paths match Input System action paths (`"UI/Submit"`, `"Player/TogglePlayback"`) —
`{ActionMap}/{Action}`. `Subscribe` and `Unsubscribe` throw on an unknown path; `TrySubscribe`
and `TryUnsubscribe` are the non-throwing pair, useful when a caller doesn't know in advance
whether a given build of the input actions asset defines the action. `priority` follows the same
convention as [priority events](../events/priority-events.md) generally: lower values run first.

## Modifiers

`KeyboardModifiers` is a `[Flags]` enum with three modifier flags — `Shift`, `Control`, `Alt` —
plus `None`. Its documentation defines `Control` as Ctrl on Windows/Linux and typically Command
on macOS, and `Alt` as Alt on Windows/Linux and Option on macOS.
`KeyboardModifiersExtensions.HasFlagFast` is a branch-free alternative to `Enum.HasFlag` for
this type:

```csharp
using Vecerdi.Extensions.UnityCore.Input;

KeyboardModifiers pressed = provider.GetPressedModifiers();
if (pressed.HasFlagFast(KeyboardModifiers.Control)) {
    // ...
}
```

`IsModifierPressed(KeyboardModifiers.None)` always returns `true` — an empty requirement is
vacuously satisfied — which makes it safe to call unconditionally when a shortcut has no
modifier requirement. `IsModifierSupported` exists because not every provider can observe every
modifier; check it before relying on a modifier query if you're writing provider-agnostic code.

## Contexts: exclusive and disabled

`PushExclusiveContext` and `PushDisabledContext` push onto an internal context stack and
immediately recompute which actions are disabled; disposing the returned `IDisposable` pops
that context and recomputes again. Both are the mechanism for modal UI or exclusive input modes
(the doc comment gives vimium-like navigation as the motivating example) that need most or all
shortcuts suppressed for as long as the mode is active:

```csharp
using Vecerdi.Extensions.UnityCore.Input;

using (provider.PushExclusiveContext("HintNavigation", "UI/Cancel", "UI/Submit")) {
    // Only UI/Cancel and UI/Submit fire while this scope is active.
    await RunHintNavigationAsync(cancellationToken);
} // Popped here: the stack reverts to whatever was active before.
```

An exclusive context disables every action *except* the ones listed; a disabled context
disables *only* the ones listed and leaves everything else as-is. Recomputation walks the whole
stack from the bottom (oldest) context to the top (newest) and only ever sets an action's
context-disabled flag to `true` — it never re-enables one a lower context already disabled.
Because the operation is purely additive, the same action ends up disabled if *any* context on
the stack disables it, regardless of push order; the stack's real job is tracking *which*
contexts are currently active, not layering priority between them.

Contexts don't have to be disposed in LIFO order. Disposing a context in the middle of the stack
removes just that entry and rebuilds the rest preserving their relative order, then recomputes —
so a long-lived exclusive context and a short-lived disabled context nested inside it can be
popped in either order without disturbing the other.

> [!NOTE]
> `SimpleKeyboardShortcutsProvider`'s `DisableAction`, `EnableAction`, and `IsActionEnabled`
> only affect actions that already exist in its internal registry — which happens lazily, the
> first time something calls `Subscribe` or `TrySubscribe` for that path (see below). Calling
> `DisableAction` on a path nothing has subscribed to yet is a silent no-op, and
> `IsActionEnabled` reports `false` for it, indistinguishable from "found but disabled."

## The static locator

`KeyboardShortcuts` is the DI-free entry point: a static class holding a single provider
instance, set once during application startup.

| Member | Description |
|---|---|
| `IsInitialized` | Whether a provider has been set |
| `Provider` | The current provider; throws `InvalidOperationException` if none has been set |
| `SetProvider(provider)` | Installs the provider; throws `InvalidOperationException` if one is already installed |
| `ResetProvider()` | Clears the installed provider |

`SetProvider` is intentionally one-shot per "session" — calling it twice without an intervening
`ResetProvider` throws, which surfaces double-initialization bugs immediately instead of
silently replacing one provider with another. `ResetProvider` exists for tests and reload
scenarios; in the editor, the standard place to call it is a
[play-mode exit action](play-mode.md) so static state doesn't leak a stale provider across play
sessions with domain reload disabled — see [Real-world shape](#real-world-shape) below.

```csharp
using Vecerdi.Extensions.UnityCore.Input;

if (KeyboardShortcuts.IsInitialized) {
    KeyboardShortcuts.Provider.Subscribe("UI/Cancel", CloseDialog);
}
```

## SimpleKeyboardShortcutsProvider

`SimpleKeyboardShortcutsProvider` is a `MonoBehaviour` implementation for applications that
don't need a DI-registered service. Add it to a GameObject and it registers itself via
`KeyboardShortcuts.SetProvider(this)` in `Awake`, and calls `KeyboardShortcuts.ResetProvider()`
in `OnDestroy` after disposing its managed actions.

It resolves action paths lazily against `InputSystem.actions` — Unity's project-wide actions
asset — the first time something subscribes to a path: `InputSystem.actions?.FindAction(actionPath)`,
enabling the action and wrapping it in an internal managed-action record the moment it's found.
Subscribing to the same path again reuses that record. If the path doesn't exist in the actions
asset, `Subscribe` throws and `TrySubscribe` returns `false`; nothing is cached for a path that
failed to resolve.

Per-action handlers are stored in a `PriorityEvent`, so multiple subscribers to one action path
run in priority order. `GetPressedModifiers` reads `Keyboard.current` directly (`shiftKey`,
`ctrlKey`, `altKey`) and returns `KeyboardModifiers.None` if no keyboard is connected;
`IsModifierSupported` always returns `true` for this implementation, since it can query all
three modifiers unconditionally. `IsEnabled` is backed by a `Notifiable<bool>`, which is what
drives `EnabledStateChanged`.

## Real-world shape

MediaVault.App implements its own `KeyboardShortcutsService` against the same
`IKeyboardShortcutsProvider` interface rather than using `SimpleKeyboardShortcutsProvider`
directly. It's registered through DI (`AddInputServices`/`AddKeyboardShortcuts` in
`Input/Extensions/InputServiceCollectionExtensions.cs`) and adds a typed primary `PriorityEvent`
per action — generated as public events via `[Subscribable]` — alongside the same dynamic,
path-based `Subscribe`/`Unsubscribe` surface the interface defines, so call sites can either
subscribe to `service.TogglePlaybackPerformed` directly or go through the generic path-based
API. It also calls `KeyboardShortcuts.SetProvider(instance)` itself when the DI container
creates the singleton, and registers `KeyboardShortcuts.ResetProvider` with
`PlayModeManager.RegisterExitPlayModeAction("KeyboardShortcuts.ResetProvider", KeyboardShortcuts.ResetProvider)`
so the static accessor doesn't hold a stale reference across editor play sessions — see
[Play mode](play-mode.md) for what that registration does and when it runs.

## See also

- [Play mode](play-mode.md) — the editor cleanup registry that resets `KeyboardShortcuts`'
  static provider between play sessions.
