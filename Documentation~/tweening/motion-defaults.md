---
title: Motion defaults
description: WithDefaults — the builder preset that gives every motion in the package family its easing and error behavior.
order: 1
tags: [tweening]
sources:
  - Tweening/MotionBuilderExtensions.cs
---

# Motion defaults

`MotionBuilderExtensions.WithDefaults()` is a one-call preset for LitMotion builder chains: it
applies `Ease.OutQuad` and `WithCancelOnError()`, then returns the builder for further chaining.
That's the entire implementation — but it is *the* convention of the package family. Every
animation track in Vecerdi.Extensions.UI, every `UISpinner` motion, every fade and scale helper
starts with it, which is what makes all Vecerdi.* motion feel like one system instead of a pile
of individually-tuned tweens.

```csharp
using LitMotion;
using Vecerdi.Extensions.UnityCore.Tweening;

LMotion.Create(0.0f, 1.0f, 0.25f)
    .WithDefaults()
    .Bind(canvasGroup, static (value, target) => target.alpha = value)
    .AddTo(canvasGroup);
```

## What the two defaults buy you

**`Ease.OutQuad`** replaces LitMotion's default of `Ease.Linear`. Linear easing reads as
mechanical for UI; a quadratic ease-out — fast start, gentle landing — is the package family's
baseline for everything from opacity fades to panel slides.

**`WithCancelOnError()`** changes what happens when an exception escapes the motion's bind
callback. Without it, LitMotion reports the exception to its unhandled-exception handler and
keeps the motion running, so a broken callback throws again on every update for the rest of the
motion's life. With it, the first exception cancels the motion (the exception is still
reported). Since bind callbacks routinely touch Unity objects that can disappear mid-motion,
cancel-on-error turns a per-frame error storm into a single logged failure.

## Overriding the ease

`WithDefaults` sets the ease by calling `WithEase` on the builder, and later builder calls
overwrite earlier ones — so the idiom for a custom ease is `WithDefaults` first, the specific
ease after it. This is exactly how the animation tracks in Vecerdi.Extensions.UI apply their
Inspector-configured easing; from `Animations/Tracks/OpacityTrack.cs`:

```csharp
return LMotion.Create(target.alpha, value, duration)
    .WithDefaults()
    .WithEase(easing)   // the track's configured ease wins over OutQuad
    .Bind(target, static (value, target) => target.alpha = value)
    .AddTo(target)
    .ToUniTask(cancellationToken);
```

`UISpinner` does the same to get linear rotation while keeping cancel-on-error:

```csharp
LMotion.Create(start, end, duration).WithDefaults().WithEase(Ease.Linear).Bind(...)
```

Order matters in the other direction too: a `WithEase` *before* `WithDefaults` would be silently
overwritten by `OutQuad`. Keep `WithDefaults` as the first configuration call in the chain and
the rule stays simple — defaults first, specifics after.

> [!TIP]
> Treat a bare `LMotion.Create(...)` without `WithDefaults` as a code smell in this codebase.
> If a motion genuinely wants linear easing, write `WithDefaults().WithEase(Ease.Linear)` so it
> still opts into cancel-on-error and visibly acknowledges the convention.

## See also

- [Callbacks and lifetime](callbacks-and-lifetime.md) — `LCallback`, `UpdateLayout`, and tying
  motion handles to object lifetime.
