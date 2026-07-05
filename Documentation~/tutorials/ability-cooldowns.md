---
title: Ability cooldowns
description: Build an ability-bar slot whose cooldown re-enables through a DelayedCall and whose spam feedback is rate-limited with a ThrottledCall, with a radial sweep driven by LitMotion.
order: 4
tags: [tutorials, async]
sources:
  - Async/DelayedCall.cs
  - Async/ThrottledCall.cs
  - Async/AsyncHandler.cs
---

# Ability cooldowns

An ability button has two timing problems that pull in opposite directions. After a cast, the
ability has to *stay disabled for a fixed duration* and then re-enable itself once — a single
delayed call. And while it's disabled, a player mashing the button shouldn't trigger the "not
ready" buzzer forty times a second — the feedback needs *rate limiting*. This tutorial builds an
`AbilitySlot` that solves the first with [`DelayedCall`](../async/delayed-and-throttled-calls.md)
and the second with [`ThrottledCall`](../async/delayed-and-throttled-calls.md), with the cooldown
sweep animated by LitMotion on top.

## What you'll build

One slot component. Casting fires an event, starts a cooldown that re-enables the slot when it
elapses, and sweeps a radial overlay from full to empty. Casting *while on cooldown* plays a
throttled "blocked" cue instead. A public `ResetCooldown` makes the slot instantly ready again —
the hook a cooldown-reset item would call.

```
click ─▶ ready?
          ├─ yes ─▶ Cast event ─▶ DelayedCall.Reschedule(cooldown) ──(elapsed)──▶ ready = true
          │                     └─ LMotion sweep 1 ▸ 0  (cosmetic)
          └─ no  ─▶ ThrottledCall.Invoke(0.5s) ─▶ blocked cue  (at most twice a second)
```

<!-- CAPTURE: A game ability/action bar with four or five ability icons, one of them mid-cooldown
     showing a dark radial sweep overlay partway around and a dimmed icon. Crop to the ability
     bar. -->
![An ability bar with one ability on cooldown](images/ability-cooldowns-bar.png)

## 1. The slot and the cast gate

The slot wires itself to a `Button` and gates casting on a simple `m_IsReady` flag. Everything
else hangs off `TryCast`:

```csharp
using System;
using UnityEngine;
using UnityEngine.UI;
using Vecerdi.Extensions.UnityCore.Async;

namespace Game.Abilities;

public sealed class AbilitySlot : MonoBehaviour {
    [SerializeField] private Button m_CastButton = null!;
    [SerializeField] private Image m_CooldownSweep = null!;
    [SerializeField] private float m_CooldownSeconds = 5f;

    private readonly DelayedCall m_CooldownCall = new();
    private readonly ThrottledCall m_BlockedFeedback = new();

    private bool m_IsReady = true;

    public event Action? Cast;

    private void OnEnable() {
        m_CastButton.onClick.AddListener(TryCast);
    }

    private void OnDisable() {
        m_CastButton.onClick.RemoveListener(TryCast);
        m_CooldownCall.Cancel();
        m_BlockedFeedback.Cancel();
    }

    private void TryCast() {
        if (!m_IsReady) {
            // handled in step 3
            return;
        }

        m_IsReady = false;
        Cast?.Invoke();
        BeginCooldown(); // step 2
    }
}
```

> [!WARNING]
> Both `m_CooldownCall` and `m_BlockedFeedback` must be constructed with `= new()` at the field.
> `DelayedCall` and `ThrottledCall` are readonly structs that allocate their internal state in a
> field initializer, so a `default`-valued one throws `NullReferenceException` on first use. See
> [Delayed and throttled calls](../async/delayed-and-throttled-calls.md#delayedcall-debouncing).

The `Cast` event is what the rest of the game listens to — a projectile spawner, an animation
trigger, a mana-cost deduction. The slot doesn't know or care what casting *does*; it only owns
the button, the timing, and the readiness.

## 2. Start the cooldown with DelayedCall

`DelayedCall.Reschedule(delay, action)` schedules `action` to run once after `delay`, cancelling
any call it already had pending. For a cooldown that's exactly the shape you want: schedule the
"ready again" flip for `m_CooldownSeconds` from now. Alongside it, a LitMotion tween sweeps the
radial overlay down purely for show:

```csharp
using LitMotion;
using Vecerdi.Extensions.UnityCore.Tweening;

private MotionHandle m_SweepHandle;

private void BeginCooldown() {
    if (m_SweepHandle.IsActive()) {
        m_SweepHandle.Cancel();
    }

    m_CooldownSweep.fillAmount = 1f;
    m_SweepHandle = LMotion.Create(1f, 0f, m_CooldownSeconds)
        .WithDefaults()
        .WithEase(Ease.Linear)
        .Bind(m_CooldownSweep, static (value, sweep) => sweep.fillAmount = value)
        .AddTo(m_CooldownSweep);

    m_CooldownCall.Reschedule(TimeSpan.FromSeconds(m_CooldownSeconds), () => m_IsReady = true);
}
```

The tween and the `DelayedCall` are deliberately separate concerns: the tween is cosmetic and can
be interrupted or restyled freely, while the `DelayedCall` owns the one fact that matters for
gameplay — *when the ability becomes castable again.* Keeping the authoritative flip in the
`DelayedCall` rather than reading it off `m_SweepHandle.IsActive()` means a designer can swap the
sweep for a number, a shrinking bar, or nothing at all without touching the readiness logic.
`WithDefaults().WithEase(Ease.Linear)` opts the sweep into the package's cancel-on-error
convention while overriding the house ease for a constant-rate sweep — see
[Motion defaults](../tweening/motion-defaults.md). `AddTo(m_CooldownSweep)` ties the motion to the
overlay's lifetime so a destroyed slot can't leave a tween writing into a dead `Image`.

<!-- CAPTURE: A single ability icon at the moment of cast, the radial sweep overlay full (just
     starting to unwind) and the icon dimmed. Crop tightly to the one icon. -->
![An ability icon the instant its cooldown starts](images/ability-cooldowns-sweep.png)

## 3. Rate-limit the blocked-cast feedback with ThrottledCall

Now fill in the "not ready" branch. A held or mashed button can fire `onClick` many times a
second; playing a buzzer and shaking the icon on every one of those is a headache. `ThrottledCall.Invoke(interval, action)`
runs the action immediately on the first call, then swallows further calls until `interval` has
passed, guaranteeing the cue plays *at most* once every half-second no matter how fast the clicks
arrive:

```csharp
private void TryCast() {
    if (!m_IsReady) {
        m_BlockedFeedback.Invoke(TimeSpan.FromSeconds(0.5), PlayBlockedFeedback);
        return;
    }

    m_IsReady = false;
    Cast?.Invoke();
    BeginCooldown();
}

private void PlayBlockedFeedback() {
    // Play a short "not ready" sound, flash the icon red, nudge it — whatever your UI does.
    if (m_SweepHandle.IsActive()) {
        // a tiny confirmation that the cooldown is still running
        m_CooldownSweep.color = Color.red;
    }
}
```

`ThrottledCall` fires on both the leading edge (the first click, right away) and the trailing edge
(one more when the interval closes, if calls kept arriving), so the feedback feels responsive
without ever machine-gunning. Because only the delegate from the *scheduling* call runs on the
trailing edge, don't close over a per-click value here — if the blocked cue needed the click count
or position, you'd stash the latest in a field and read it inside `PlayBlockedFeedback`, exactly as
[the throttling guide](../async/delayed-and-throttled-calls.md#throttledcall-rate-limiting)
describes.

## 4. Reset the cooldown on demand

A cooldown-reset pickup, an ultimate that refreshes everything, a debug shortcut — plenty of
things want to end a cooldown early. `DelayedCall.Cancel()` drops the pending "ready" flip without
scheduling a replacement, so cancelling the call and flipping the flag by hand makes the slot
instantly castable:

```csharp
public void ResetCooldown() {
    m_CooldownCall.Cancel();
    if (m_SweepHandle.IsActive()) {
        m_SweepHandle.Cancel();
    }

    m_CooldownSweep.fillAmount = 0f;
    m_CooldownSweep.color = Color.white;
    m_IsReady = true;
}
```

Note the asymmetry with `Reschedule`: `Reschedule` would *restart* a full cooldown, which is what
you want when the ability is cast again, but here you want to *end* the cooldown, so it's `Cancel`
plus a manual flip. The `DelayedCall` is doing exactly one job — "run this once, later, unless I
tell you otherwise" — and both `Reschedule` and `Cancel` are ways of telling it otherwise.

## 5. Teardown

`OnEnable`/`OnDisable` already handle the listener and cancel both timers on the way out (shown in
step 1). That `Cancel` pair matters: a slot disabled mid-cooldown shouldn't have a pending
`DelayedCall` flip its `m_IsReady` back to `true` after it's gone, and a pending throttled trailing
call shouldn't fire a buzzer into a disabled UI. Cancelling both on disable closes those windows;
the `AddTo(m_CooldownSweep)` on the sweep motion takes care of the tween the same way.

<!-- CAPTURE: The ability bar with one slot flashing its blocked-cast feedback — icon tinted red /
     shaking — while still on cooldown, the player clearly having clicked a not-ready ability.
     Crop to the ability bar. -->
![The blocked-cast feedback on a not-ready ability](images/ability-cooldowns-blocked.png)

## The complete slot

The full component is available as a copyable file at
[`assets/AbilitySlot.cs`](../assets/AbilitySlot.cs).

```csharp
using System;
using LitMotion;
using UnityEngine;
using UnityEngine.UI;
using Vecerdi.Extensions.UnityCore.Async;
using Vecerdi.Extensions.UnityCore.Tweening;

namespace Game.Abilities;

public sealed class AbilitySlot : MonoBehaviour {
    [SerializeField] private Button m_CastButton = null!;
    [SerializeField] private Image m_CooldownSweep = null!;
    [SerializeField] private float m_CooldownSeconds = 5f;

    private readonly DelayedCall m_CooldownCall = new();
    private readonly ThrottledCall m_BlockedFeedback = new();

    private MotionHandle m_SweepHandle;
    private bool m_IsReady = true;

    public event Action? Cast;

    private void OnEnable() {
        m_CastButton.onClick.AddListener(TryCast);
    }

    private void OnDisable() {
        m_CastButton.onClick.RemoveListener(TryCast);
        m_CooldownCall.Cancel();
        m_BlockedFeedback.Cancel();
    }

    private void TryCast() {
        if (!m_IsReady) {
            m_BlockedFeedback.Invoke(TimeSpan.FromSeconds(0.5), PlayBlockedFeedback);
            return;
        }

        m_IsReady = false;
        Cast?.Invoke();
        BeginCooldown();
    }

    private void BeginCooldown() {
        if (m_SweepHandle.IsActive()) {
            m_SweepHandle.Cancel();
        }

        m_CooldownSweep.fillAmount = 1f;
        m_SweepHandle = LMotion.Create(1f, 0f, m_CooldownSeconds)
            .WithDefaults()
            .WithEase(Ease.Linear)
            .Bind(m_CooldownSweep, static (value, sweep) => sweep.fillAmount = value)
            .AddTo(m_CooldownSweep);

        m_CooldownCall.Reschedule(TimeSpan.FromSeconds(m_CooldownSeconds), () => m_IsReady = true);
    }

    public void ResetCooldown() {
        m_CooldownCall.Cancel();
        if (m_SweepHandle.IsActive()) {
            m_SweepHandle.Cancel();
        }

        m_CooldownSweep.fillAmount = 0f;
        m_CooldownSweep.color = Color.white;
        m_IsReady = true;
    }

    private void PlayBlockedFeedback() {
        if (m_SweepHandle.IsActive()) {
            m_CooldownSweep.color = Color.red;
        }
    }
}
```

## Where to go next

- [Delayed and throttled calls](../async/delayed-and-throttled-calls.md) — the full contract for
  both structs, the leading/trailing-edge rules, and the closure caveat.
- [AsyncHandler](../async/async-handler.md) — the latest-wins cancellation scope both structs wrap;
  reach for it directly when the deferred work is itself async and needs a token.
- [Motion defaults](../tweening/motion-defaults.md) and
  [callbacks and lifetime](../tweening/callbacks-and-lifetime.md) — the LitMotion conventions
  behind the sweep, including tying a motion handle to an object's lifetime.
- [Debounced search](debounced-search.md) — `DelayedCall` in its other classic role, debouncing a
  burst of triggers down to the last one.
