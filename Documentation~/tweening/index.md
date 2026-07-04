---
title: Tweening
description: The package's LitMotion conventions — shared motion defaults, callback motions, layout rebuilding, and motion handle lifetime.
order: 0
tags: [index, tweening]
---

# Tweening

The package animates with [LitMotion](https://github.com/AnnulusGames/LitMotion), and this area
documents the thin layer of conventions it adds on top rather than LitMotion itself. The layer
is deliberately small — four static classes in `Vecerdi.Extensions.UnityCore.Tweening` — but it
shapes every motion in the Vecerdi.* family: one call configures the house easing and error
behavior, and one call ties a motion handle to the lifetime of the object it animates.

[`WithDefaults`](motion-defaults.md) is the convention to learn first. Every animation track in
Vecerdi.Extensions.UI starts its builder chain with it, so all UI motion shares the same easing
default and cancels itself instead of throwing every frame when a bind callback fails.

The [callbacks and lifetime](callbacks-and-lifetime.md) article covers the rest: `LCallback`
turns a zero-duration motion into a one-shot scheduler that composes into sequences,
`LMotionExtras.UpdateLayout` keeps a `RectTransform` hierarchy re-laying-out while something else
animates its size, and `CancelOnDestroy` stops a motion when the object it writes to is
destroyed — essential for motions that outlive no one but aren't bound to a component's
lifecycle by LitMotion itself.

## Articles

| Article | What it covers |
|---|---|
| [Motion defaults](motion-defaults.md) | `WithDefaults` — the house builder preset, and how to override it |
| [Callbacks and lifetime](callbacks-and-lifetime.md) | `LCallback` scheduler motions, `UpdateLayout`, and `CancelOnDestroy` |

## Types at a glance

| Type | Documented in |
|---|---|
| `MotionBuilderExtensions` | [Motion defaults](motion-defaults.md) |
| `LCallback`, `LMotionExtras` | [Callbacks and lifetime](callbacks-and-lifetime.md) |
| `MotionHandleExtensions` | [Callbacks and lifetime](callbacks-and-lifetime.md) |
