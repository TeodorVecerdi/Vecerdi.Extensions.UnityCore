---
title: Callbacks and lifetime
description: LCallback scheduler motions, UpdateLayout for animated layouts, and CancelOnDestroy for tying motion handles to object lifetime.
order: 2
tags: [tweening]
sources:
  - Tweening/LCallback.cs
  - Tweening/LMotionExtras.cs
  - Tweening/MotionHandleExtensions.cs
---

# Callbacks and lifetime

Three small helpers round out the package's LitMotion layer: `LCallback` runs a plain callback
*as* a motion so it composes with everything else motion-shaped, `LMotionExtras.UpdateLayout`
keeps Unity's layout system in step with an animation, and `CancelOnDestroy` stops a motion when
the object it animates is destroyed. All live in `Vecerdi.Extensions.UnityCore.Tweening`.

## LCallback: a callback as a motion

`LCallback.Create(action)` builds a zero-duration motion whose only job is to invoke `action` on
completion, started with LitMotion's `RunWithoutBinding()`. `Create(delay, action)` is the same
with a delay — LitMotion as a one-shot timer. Both return a motion handle, which is the point:
the callback can be cancelled, awaited, or composed into a sequence like any other motion.

| Member | Description |
|---|---|
| `Create(Action action)` | Runs `action` at the next motion update; returns the motion handle |
| `Create(float delay, Action action)` | Runs `action` after `delay` seconds |

Sequences are where this earns its keep. `UISpinner` in Vecerdi.Extensions.UI joins one into its
intro sequence to flip rendering state at an exact point in the timeline:

```csharp
using LitMotion;
using Vecerdi.Extensions.UnityCore.Tweening;

sequenceBuilder
    .Append(Rotate(0.0f, 2.0f * Mathf.PI, m_InitialSpinDuration))
    .Join(LCallback.Create(() => {
        OffsetRotationByArcLength = 1.0f;
        Image.SetVerticesDirty();
    }));
```

For a standalone delayed action outside motion-land, prefer
[`DelayedCall`](../async/delayed-and-throttled-calls.md) — `LCallback` is for callbacks that
need to *be* a motion.

## UpdateLayout: animating layout-driven hierarchies

Unity's layout groups don't notice when a motion animates a `LayoutElement` or a
`RectTransform` size — they re-layout on their own schedule, so animated size changes visibly
lag or never propagate. `LMotionExtras.UpdateLayout(duration, layoutRoot)` fixes this by running
a motion for `duration` that calls `LayoutRebuilder.MarkLayoutForRebuild(layoutRoot)` every
update, forcing a rebuild each frame while your real animation runs alongside it:

```csharp
// Run for as long as the size animation, keeping the layout live throughout.
LMotionExtras.UpdateLayout(duration, m_PanelRoot);
```

The returned motion handle is already tied to `layoutRoot` via `CancelOnDestroy` (below), so a
destroyed panel doesn't leave a rebuild loop running. Vecerdi.Extensions.UI wraps exactly this
call as its `RebuildLayoutTrack`, joining it to size-animating tracks of the same duration.

> [!NOTE]
> Marking a layout for rebuild every frame for the duration is deliberate brute force — cheap
> for a panel, not free for a deep hierarchy. Point `layoutRoot` at the smallest transform that
> contains the animated layout, not the whole screen.

## CancelOnDestroy: motion handles and object lifetime

A motion is not automatically tied to the objects its callbacks touch. Start one with
`RunWithoutBinding`, bind it with a closure, or hold a sequence handle, and it keeps updating
after the target is destroyed — the callback then dereferences a dead Unity object and throws
every update (or, [with the package defaults](motion-defaults.md), cancels after the first
logged error). Looping motions are the worst case: `WithLoops(-1)` never completes, so without
an explicit tie to a lifetime it runs until something cancels it.

`MotionHandleExtensions.CancelOnDestroy` is that tie. It registers the motion handle's
`TryCancel` on the target's destroy cancellation token and hands the same handle back:

| Member | Description |
|---|---|
| `CancelOnDestroy<T>(T target) where T : Component` | Cancels the motion when the component's GameObject is destroyed |
| `CancelOnDestroy(GameObject target)` | Same, keyed on a GameObject |

`TypingIndicator` in Vecerdi.Extensions.UI shows the canonical shape — an infinite looping
motion bound to a dot, cancelled when that dot goes away:

```csharp
m_Handles[i] = LMotion.Create(0.0f, 1.0f, cycleDuration)
    .WithDefaults()
    .WithEase(Ease.Linear)
    .WithLoops(-1)
    .Bind(dot, (t, target) => { /* bounce the dot */ })
    .CancelOnDestroy(dot);
```

It also works on handles that never came from a single `Bind` call: `UISpinner` runs its whole
looping sequence with `sequenceBuilder.Run(...).CancelOnDestroy(this)`.

LitMotion ships its own `AddTo(handle, component)` for the same purpose; it attaches a linker
component to the target GameObject, where `CancelOnDestroy` registers on the destroy
cancellation token and adds nothing to the scene. The package family uses `CancelOnDestroy` for
unbound and sequence handles, and `AddTo` inside builder chains that already end in a bound
motion — either way, the rule is the same:

> [!WARNING]
> Every motion that can outlive a frame must be tied to a lifetime — `CancelOnDestroy`, `AddTo`,
> a stored handle you cancel in `OnDisable`, or a `ToUniTask(cancellationToken)` with a real
> token. An unmanaged motion on a destroyed object is a per-frame exception generator you'll
> find in the log long after the scene that caused it is gone.

## See also

- [Motion defaults](motion-defaults.md) — `WithDefaults`, which `UpdateLayout` and the samples
  above build on.
- [Delayed and throttled calls](../async/delayed-and-throttled-calls.md) — scheduling callbacks
  outside motion-land.
