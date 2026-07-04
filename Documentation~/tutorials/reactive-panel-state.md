---
title: Reactive panel state
description: Build a settings-panel state model with a Subscribable Notifiable, priority-ordered reactions, an exclusive keyboard-shortcut context, and a fade animation.
order: 3
tags: [tutorials, events]
sources:
  - Notifiable/
  - Events/
  - Input/
  - BaseUIBehaviour.cs
---

# Reactive panel state

A settings panel needs more than "visible or not": opening it should suppress gameplay keyboard
shortcuts so a hotkey typed into a text field doesn't leak through to whatever is behind it, and
several independent things need to react to it opening and closing in a specific order — the
input context first, then the animation, then everything else. This tutorial builds a
`SettingsPanelController` around a single [`Notifiable<T>`](../events/notifiable.md) exposed as a
[`[Subscribable]`](../events/priority-events.md#the-subscribable-generator) property, with
subscribers ordered by [priority](../events/priority-events.md), a
[keyboard-shortcut context](../utilities/keyboard-shortcuts.md), and a fade animation through
[`AsFadeable`](../ui/fadeable-and-scaleable.md).

## 1. Model the state as a Notifiable<T>

```csharp
using Vecerdi.Extensions.UnityCore;
using Vecerdi.Extensions.UnityCore.Events;
using Vecerdi.Extensions.UnityCore.Notifiable;

namespace Game.Settings;

public enum SettingsPanelState {
    Closed,
    Open,
}

public sealed partial class SettingsPanelController : BaseUIBehaviour {
    [Subscribable] private readonly Notifiable<SettingsPanelState> m_PanelState = new(SettingsPanelState.Closed);

    public void Open() => m_PanelState.Value = SettingsPanelState.Open;
    public void Close() => m_PanelState.Value = SettingsPanelState.Closed;
}
```

> [!WARNING]
> `[Subscribable]` is emitted by a companion analyzer package
> (`Vecerdi.Extensions.UnityCore.Analyzers`), and it only adds members to a class declared
> `partial` — `SettingsPanelController` has to stay `partial` for the rest of this tutorial to
> compile. The analyzer reports a diagnostic with a code fix if you forget.

For a `Notifiable<T>` field, the generator's default property name appends `Changed` to the
field name with its `m_` prefix stripped: `m_PanelState` becomes `PanelStateChanged`, an
`ISubscribable<SettingsPanelState>`. Calling `Open()`/`Close()` sets `Value`, which — because
`Notifiable<T>.Value`'s setter compares with `Equals` first — only notifies subscribers when the
state actually changes; calling `Open()` twice in a row is harmless.

## 2. Order the reactions with priorities

Three independent things need to happen when the state changes, in this order: shortcuts get
suppressed or restored *before* anything else runs, the panel fades, and only then does an
external listener (analytics, say) find out. `+=` always subscribes at priority `0`, so an
explicit order means calling `Subscribe` directly on the generated property, which is an
`ISubscribable<T>`:

```csharp
private const int KeyboardContextPriority = 0;
private const int AnimationPriority = 10;
private const int NotifyPriority = 20;

private void OnEnable() {
    PanelStateChanged.Subscribe(OnStateChangedForKeyboard, priority: KeyboardContextPriority);
    PanelStateChanged.Subscribe(OnStateChangedForAnimation, priority: AnimationPriority);
    PanelStateChanged.Subscribe(OnStateChangedForNotify, priority: NotifyPriority);
}

private void OnDisable() {
    PanelStateChanged.Unsubscribe(OnStateChangedForKeyboard);
    PanelStateChanged.Unsubscribe(OnStateChangedForAnimation);
    PanelStateChanged.Unsubscribe(OnStateChangedForNotify);
}
```

Lower priority numbers run first, so the keyboard context is already pushed (or popped) by the
time the animation handler runs, and the animation has already started by the time the notify
handler logs the transition. All three run synchronously inside the same `Value` setter call —
see [Priority events](../events/priority-events.md) for what happens if a handler subscribes or
unsubscribes from within another handler mid-invocation, which this controller doesn't need to
worry about but is worth knowing.

## 3. Push an exclusive keyboard context while open

`OnStateChangedForKeyboard` is the first handler to run, so it's the natural place to gate
input. `KeyboardShortcuts.Provider.PushExclusiveContext` disables every shortcut except the ones
named, and returns an `IDisposable` that restores the previous state when disposed:

```csharp
using System;
using Vecerdi.Extensions.UnityCore.Input;

private IDisposable? m_InputContext;

private void OnStateChangedForKeyboard(SettingsPanelState state) {
    if (state == SettingsPanelState.Open) {
        m_InputContext = KeyboardShortcuts.Provider.PushExclusiveContext("SettingsPanel", "UI/Cancel");
    } else {
        m_InputContext?.Dispose();
        m_InputContext = null;
    }
}
```

While the panel is open, only `"UI/Cancel"` reaches its handlers — every other shortcut in the
project is suppressed until the context is popped. Dispose defensively in `OnDisable` too, in
case the panel is torn down while still open:

```csharp
private void OnDisable() {
    // ...unsubscribes from the previous step...
    m_InputContext?.Dispose();
    m_InputContext = null;
}
```

`KeyboardShortcuts.Provider` throws if nothing has called `KeyboardShortcuts.SetProvider` yet;
guard with `KeyboardShortcuts.IsInitialized` if this controller might run before the host
application installs one. See [Keyboard shortcuts](../utilities/keyboard-shortcuts.md) for the
full context-stack semantics, including how an exclusive context and a disabled context nested
inside it pop independently of order — `PushDisabledContext` is the other half of that pair,
useful when the panel should only suppress a handful of specific shortcuts instead of everything.

## 4. Fade the panel with AsFadeable

The animation handler runs second, once the input context is already settled. `BaseUIBehaviour`
hands out an `IFadeable` over a `CanvasGroup` it adds if the panel doesn't already have one, and
`AnimateAlpha` returns a LitMotion `MotionHandle` you can await through `ToUniTask`:

```csharp
using Cysharp.Threading.Tasks;
using LitMotion;
using Vecerdi.Extensions.UnityCore.Async;

private readonly AsyncHandler m_AnimationHandler = new();

private void OnStateChangedForAnimation(SettingsPanelState state) {
    UniTask.Void(async () => {
        using var scope = m_AnimationHandler.Create(destroyCancellationToken);
        var cancellationToken = scope.Token;

        if (state == SettingsPanelState.Open) {
            gameObject.SetActive(true);
            await AsFadeable(manageRaycasting: true).AnimateAlpha(0f, 1f, 0.2f).ToUniTask(cancellationToken);
        } else {
            await AsFadeable(manageRaycasting: true).AnimateAlpha(1f, 0f, 0.2f).ToUniTask(cancellationToken);
            gameObject.SetActive(false);
        }
    });
}
```

`m_AnimationHandler` guards against overlapping fades: if `Close()` runs while the opening fade
is still animating, the new `Create()` call cancels the previous scope's token, `ToUniTask`
observes the cancellation, and the closing fade takes over from wherever the opening fade left
off. `FadeableBehaviour` also cancels its own in-flight motion at the start of every
`AnimateAlpha` call regardless, but guarding the `await` here additionally stops
`gameObject.SetActive(false)` from running after a `Close()` that was itself superseded by a
later `Open()`. `manageRaycasting: true` keeps the panel from blocking clicks while it's still
fading in or fully transparent. See [Fadeable and scaleable](../ui/fadeable-and-scaleable.md) for
`IScaleable`'s parallel contract and the raw `IFadeable` member table.

## 5. The last reaction: notify

The lowest-priority handler runs last and doesn't need any package API beyond the value it was
handed — this is the seam where analytics, a tutorial-hint system, or a save-on-close routine
would attach:

```csharp
using UnityEngine;

private void OnStateChangedForNotify(SettingsPanelState state) {
    Debug.Log($"Settings panel state changed to {state}.");
}
```

## The complete controller

```csharp
using System;
using Cysharp.Threading.Tasks;
using LitMotion;
using UnityEngine;
using Vecerdi.Extensions.UnityCore;
using Vecerdi.Extensions.UnityCore.Async;
using Vecerdi.Extensions.UnityCore.Events;
using Vecerdi.Extensions.UnityCore.Input;
using Vecerdi.Extensions.UnityCore.Notifiable;

namespace Game.Settings;

public enum SettingsPanelState {
    Closed,
    Open,
}

public sealed partial class SettingsPanelController : BaseUIBehaviour {
    private const int KeyboardContextPriority = 0;
    private const int AnimationPriority = 10;
    private const int NotifyPriority = 20;

    [Subscribable] private readonly Notifiable<SettingsPanelState> m_PanelState = new(SettingsPanelState.Closed);

    private readonly AsyncHandler m_AnimationHandler = new();
    private IDisposable? m_InputContext;

    public void Open() => m_PanelState.Value = SettingsPanelState.Open;
    public void Close() => m_PanelState.Value = SettingsPanelState.Closed;

    private void OnEnable() {
        PanelStateChanged.Subscribe(OnStateChangedForKeyboard, priority: KeyboardContextPriority);
        PanelStateChanged.Subscribe(OnStateChangedForAnimation, priority: AnimationPriority);
        PanelStateChanged.Subscribe(OnStateChangedForNotify, priority: NotifyPriority);
    }

    private void OnDisable() {
        PanelStateChanged.Unsubscribe(OnStateChangedForKeyboard);
        PanelStateChanged.Unsubscribe(OnStateChangedForAnimation);
        PanelStateChanged.Unsubscribe(OnStateChangedForNotify);
        m_InputContext?.Dispose();
        m_InputContext = null;
    }

    private void OnStateChangedForKeyboard(SettingsPanelState state) {
        if (state == SettingsPanelState.Open) {
            m_InputContext = KeyboardShortcuts.Provider.PushExclusiveContext("SettingsPanel", "UI/Cancel");
        } else {
            m_InputContext?.Dispose();
            m_InputContext = null;
        }
    }

    private void OnStateChangedForAnimation(SettingsPanelState state) {
        UniTask.Void(async () => {
            using var scope = m_AnimationHandler.Create(destroyCancellationToken);
            var cancellationToken = scope.Token;

            if (state == SettingsPanelState.Open) {
                gameObject.SetActive(true);
                await AsFadeable(manageRaycasting: true).AnimateAlpha(0f, 1f, 0.2f).ToUniTask(cancellationToken);
            } else {
                await AsFadeable(manageRaycasting: true).AnimateAlpha(1f, 0f, 0.2f).ToUniTask(cancellationToken);
                gameObject.SetActive(false);
            }
        });
    }

    private void OnStateChangedForNotify(SettingsPanelState state) {
        Debug.Log($"Settings panel state changed to {state}.");
    }
}
```

## Where to go next

- [Notifiable](../events/notifiable.md) — the full `Notifiable<T>` surface, equality semantics,
  and `SetValueAndForceNotify`.
- [Priority events](../events/priority-events.md) — subscription ordering, the
  `ISubscribable`/`IInvokable` split, and the `[Subscribable]` generator in full.
- [Keyboard shortcuts](../utilities/keyboard-shortcuts.md) — `PushDisabledContext`, the static
  `KeyboardShortcuts` locator, and how nested contexts pop independently of order.
- [Fadeable and scaleable](../ui/fadeable-and-scaleable.md) — `IScaleable`, raycast management,
  and using `AsFadeable` outside `BaseUIBehaviour`.
