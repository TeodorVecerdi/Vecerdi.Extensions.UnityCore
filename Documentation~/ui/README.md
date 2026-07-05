---
title: UI
description: Fade and scale animation primitives for CanvasGroup and Transform, plus a scene helper for mirroring RectTransform geometry.
order: 0
tags: [index, ui]
---

# UI

The UI area is small on purpose: two animation contracts and one scene helper, everything else
in the package's UI story lives in Vecerdi.Extensions.UI. [`IFadeable`](fadeable-and-scaleable.md)
and [`IScaleable`](fadeable-and-scaleable.md) describe "this thing can be faded" and "this thing
can be scaled" without committing to a concrete component — `FadeableBehaviour` implements the
former over a `CanvasGroup`, `ScaleableBehaviour` implements the latter over a `Transform`, and
both build their motions on the [tweening](../tweening/README.md) conventions. `BaseUIBehaviour`
is the usual entry point: its `AsFadeable()`/`AsScaleable()` methods hand back a cached instance
without you ever constructing one directly.

[`MatchRectTransform`](match-rect-transform.md) is unrelated to animation: it is an
Inspector-configured scene component that copies another `RectTransform`'s position, rotation,
scale, and size onto its own every frame, useful for mirroring a rect without reparenting it.

## Articles

| Article | What it covers |
|---|---|
| [Fadeable and scaleable](fadeable-and-scaleable.md) | The `IFadeable`/`IScaleable` contracts, their concrete behaviours, and `BaseUIBehaviour`'s cached accessors |
| [MatchRectTransform](match-rect-transform.md) | Mirroring a `RectTransform`'s geometry onto another, frame by frame |

## Types at a glance

| Type | Documented in |
|---|---|
| `IFadeable`, `IScaleable` | [Fadeable and scaleable](fadeable-and-scaleable.md) |
| `FadeableBehaviour`, `ScaleableBehaviour` | [Fadeable and scaleable](fadeable-and-scaleable.md) |
| `BaseUIBehaviour` | [Fadeable and scaleable](fadeable-and-scaleable.md) |
| `MatchRectTransform` | [MatchRectTransform](match-rect-transform.md) |
