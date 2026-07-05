---
title: Fadeable and scaleable
description: The IFadeable and IScaleable contracts, their CanvasGroup and Transform implementations, and BaseUIBehaviour's cached accessors.
order: 1
tags: [ui, animations]
sources:
  - UI/Interfaces/IFadeable.cs
  - UI/Interfaces/IScaleable.cs
  - UI/FadeableBehaviour.cs
  - UI/ScaleableBehaviour.cs
  - BaseUIBehaviour.cs
  - Tweening/MotionBuilderExtensions.cs
---

# Fadeable and scaleable

`IFadeable` and `IScaleable` describe "this thing can be faded" and "this thing can be scaled"
without committing to a concrete component. Reach for them when you write UI that animates in
and out and you don't want to care whether the target is a bespoke component that already
manages its own alpha or a plain `CanvasGroup` you're about to attach one to. The package ships
one implementation of each — `FadeableBehaviour` over a `CanvasGroup`, `ScaleableBehaviour` over
a `Transform` — and `BaseUIBehaviour` is the usual way to obtain one without constructing it
yourself.

## The IFadeable contract

| Member | Description |
|---|---|
| `IsValid` | Whether the underlying target is still alive |
| `Alpha` | The current alpha, get and set |
| `SupportsRaycasting` | Whether this implementation can toggle raycast blocking at all |
| `ManageRaycasting` | When `true`, setting `Alpha` also updates raycast blocking to match |
| `RaycastTarget` | Direct get/set of the raycast-blocking state, independent of `ManageRaycasting` |
| `AnimateAlpha(alpha, duration, configure?)` | Animates from the current `Alpha` to `alpha` |
| `AnimateAlpha(fromAlpha, toAlpha, duration, configure?)` | Animates between two explicit values |
| `CancelAlphaAnimation()` | Cancels the in-flight alpha motion, if any |

Both `AnimateAlpha` overloads return a LitMotion `MotionHandle` and accept an optional
`configure` callback that receives the `MotionBuilder` before it binds, so you can layer on
easing, loops, or callbacks the same way you would with any LitMotion motion:

```csharp
using LitMotion;
using Vecerdi.Extensions.UnityCore.UI.Interfaces;

IFadeable fadeable = GetFadeable();
fadeable.AnimateAlpha(0f, 1f, 0.2f, builder => builder.WithEase(Ease.InOutSine));
```

## The IScaleable contract

`IScaleable` mirrors the same shape for `Vector3` scale instead of alpha, minus the raycasting
members — scale has no analogous concept:

| Member | Description |
|---|---|
| `IsValid` | Whether the underlying target is still alive |
| `Scale` | The current local scale, get and set |
| `AnimateScale(scale, duration, configure?)` | Animates from the current `Scale` to `scale` |
| `AnimateScale(fromScale, toScale, duration, configure?)` | Animates between two explicit values |
| `CancelScaleAnimation()` | Cancels the in-flight scale motion, if any |

## FadeableBehaviour: over a CanvasGroup

`FadeableBehaviour` wraps a single `CanvasGroup`. Every call to either `AnimateAlpha` overload
cancels the previous motion first, so starting a new fade always wins over one still in flight —
there's no need to call `CancelAlphaAnimation()` yourself before re-animating. The motion is
built with [`WithDefaults`](../tweening/motion-defaults.md) (the package's shared ease and
cancel-on-error preset) and `CancelOnDestroy`, so the motion also stops itself if the
`CanvasGroup`'s `GameObject` is destroyed mid-animation:

```csharp
public MotionHandle AnimateAlpha(float fromAlpha, float toAlpha, float duration, Action<MotionBuilder<float, NoOptions, FloatMotionAdapter>>? configure = null) {
    m_AnimationHandle.TryCancel();
    var builder = LMotion.Create(fromAlpha, toAlpha, duration).WithDefaults().WithDebugName("FadeableBehaviour");
    configure?.Invoke(builder);
    return m_AnimationHandle = builder.Bind(this, static (value, instance) => {
        if (instance.m_CanvasGroup == null)
            return;
        instance.Alpha = value;
    }).CancelOnDestroy(m_CanvasGroup);
}
```

`SupportsRaycasting` is always `true` for `FadeableBehaviour`. Raycast management is opt-in
through `ManageRaycasting`: while it's `true`, setting `Alpha` also sets
`CanvasGroup.blocksRaycasts` to `value > 0.0f` — a fully transparent group stops blocking
raycasts, anything above zero alpha blocks them. Flipping `ManageRaycasting` from `false` to
`true` immediately syncs `blocksRaycasts` to the current alpha rather than waiting for the next
`Alpha` write. `RaycastTarget` reads and writes `blocksRaycasts` directly and is unaffected by
`ManageRaycasting` — use it when you want to control raycast blocking independently of alpha.

## ScaleableBehaviour: over a Transform

`ScaleableBehaviour` is the scale counterpart, wrapping a `Transform`. It follows the same
cancel-then-restart pattern and applies `WithDefaults`, but binds through LitMotion's
`BindToLocalScale` extension instead of a manual setter, and calls `CancelOnDestroy` on the
`Transform`:

```csharp
public MotionHandle AnimateScale(Vector3 fromScale, Vector3 toScale, float duration, Action<MotionBuilder<Vector3, NoOptions, Vector3MotionAdapter>>? configure = null) {
    m_AnimationHandle.TryCancel();
    var motionBuilder = LMotion.Create(fromScale, toScale, duration).WithDefaults();
    configure?.Invoke(motionBuilder);
    return m_AnimationHandle = motionBuilder.BindToLocalScale(transform).CancelOnDestroy(transform);
}
```

## BaseUIBehaviour: the access point

`BaseUIBehaviour` is a `MonoBehaviour` base class that hands out `IFadeable` and `IScaleable`
instances without you ever calling `new FadeableBehaviour(...)` yourself:

| Member | Description |
|---|---|
| `AsFadeable(Action<IFadeable>? configure = null)` | Returns an `IFadeable` for this behaviour |
| `AsFadeable(bool manageRaycasting)` | Shorthand for `AsFadeable(f => f.ManageRaycasting = manageRaycasting)` |
| `AsScaleable()` | Returns an `IScaleable` for this behaviour |

Both methods follow the same resolution order: if the behaviour itself already implements the
interface, that instance is returned as-is (and, for `AsFadeable`, `configure` is invoked on it).
Otherwise a wrapper is created once and cached — subsequent calls return the same instance as
long as it's still `IsValid`. The first call to `AsFadeable()` on a behaviour that doesn't
implement `IFadeable` itself adds a `CanvasGroup` via `GetOrAddComponent<CanvasGroup>()` if one
isn't already present, then wraps it in a `FadeableBehaviour`. `AsScaleable()` needs no such
setup since every `MonoBehaviour` already has a `Transform`.

```csharp
using Vecerdi.Extensions.UnityCore;
using Vecerdi.Extensions.UnityCore.UI.Interfaces;

public class Panel : BaseUIBehaviour {
    public void Show() {
        AsFadeable(manageRaycasting: true).AnimateAlpha(1f, 0.2f);
    }
}
```

> [!NOTE]
> `AsScaleable()` has no `configure` overload — unlike `AsFadeable`, there's nothing to
> configure at resolution time since `IScaleable` has no equivalent of `ManageRaycasting`.

## Beyond BaseUIBehaviour

Vecerdi.Extensions.UI generalizes the same pattern to any `Component` through
`BehaviourExtensions.AsFadeable`/`AsScaleable`, so components that don't derive from
`BaseUIBehaviour` — or that want to fade a `CanvasGroup` they don't own — can still use the same
contracts. Unlike `BaseUIBehaviour`'s accessors, these extension methods don't cache: each call
on a plain `Component` (one that isn't itself a `BaseUIBehaviour` or an `IFadeable`/`IScaleable`)
constructs a fresh wrapper, so callers that need to keep animating the same target typically
cache the result themselves, as `Vecerdi.Extensions.UI`'s tooltip view does:

```csharp
using System.Threading;
using Cysharp.Threading.Tasks;
using LitMotion;
using UnityEngine;
using Vecerdi.Extensions.UI.Extensions;
using Vecerdi.Extensions.UnityCore.UI.Interfaces;

private IFadeable Fadeable => field ??= m_CanvasGroup.AsFadeable();

public async UniTask ShowAsync(float duration, CancellationToken cancellationToken) {
    await Fadeable.AnimateAlpha(1.0f, duration).ToUniTask(cancellationToken);
}
```

## See also

- [Tweening](../tweening/README.md) — the `WithDefaults` preset and motion handle conventions
  both behaviours build on.
- [MatchRectTransform](match-rect-transform.md) — the area's other UI helper, unrelated to
  animation.
