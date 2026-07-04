---
title: MatchRectTransform
description: A scene component that mirrors another RectTransform's position, rotation, scale, and size onto its own every frame.
order: 2
tags: [ui]
sources:
  - UI/MatchRectTransform.cs
---

# MatchRectTransform

`MatchRectTransform` makes one `RectTransform` continuously mirror another: every frame it
copies the target's world position, rotation, scale, pivot, and rendered size onto the rect it
sits on. Reach for it when a UI element needs to occupy exactly the same screen space as another
without becoming its child — a highlight overlay tracking a card in a different canvas layer, a
drop shadow that must render behind its subject in the hierarchy, a hit-area that lives under a
separate raycasting root. Reparenting would solve the geometry but wreck the draw order or the
layout; matching solves only the geometry and leaves the hierarchy alone.

## Setting it up

Add the component to the `RectTransform` that should follow (it requires one, and Unity adds it
automatically on a UI object), then assign the rect to mirror in the **Target** field. That is
the whole setup — there is nothing else to configure beyond one toggle:

| Field | Default | Description |
|---|---|---|
| `Target` | — | The `RectTransform` to mirror; required, the component does nothing while it is unassigned |
| `Update In Editor` | on | Also match in edit mode, so the mirrored rect stays in sync while you move the target in the Scene view |

<!-- CAPTURE: The Inspector showing a MatchRectTransform component on a UI object,
     with the Target field assigned to another RectTransform in the scene and the
     Update In Editor toggle visible. Crop to the component header and its two fields. -->
![The MatchRectTransform component in the Inspector](images/match-rect-transform-inspector.png)

The component is `[ExecuteAlways]`, so with **Update In Editor** on you see the result live in
the editor without entering play mode. Turn the toggle off when you want to position the rect
manually at edit time and only have it snap to the target at runtime — matching then happens
only while the application is playing.

## What gets matched

Each `LateUpdate` — after layout and any scripted movement of the target have settled — the
component copies, in order: world `position`, world `rotation`, `localScale`, `pivot`, and
finally `sizeDelta`, which it sets to the target's `rect.size`.

The anchors are not copied. Both `anchorMin` and `anchorMax` are forced to the center
`(0.5, 0.5)` every frame, regardless of how the target is anchored. This is the contract:
`MatchRectTransform` matches size and pose, not anchor layout. With the anchors pinned to a
single point, `sizeDelta` alone determines the rect's dimensions, so the mirror ends up with
the target's *resolved* size — even when the target computes that size by stretching to its own
parent. The mirror therefore doesn't respond to its own parent resizing between frames; it only
ever follows the target.

> [!NOTE]
> Because the copy runs in `LateUpdate`, anything that moves the target later still — another
> `LateUpdate` that happens to run after this one, or a camera-space adjustment — can leave the
> mirror one frame behind. For targets driven by layout groups or ordinary scripts this never
> shows.

## Scripting

The only runtime surface is the `Target` property, for pointing the mirror at a different rect
on the fly:

```csharp
using UnityEngine;
using Vecerdi.Extensions.UnityCore.UI;

public class SelectionHighlight : MonoBehaviour {
    [SerializeField] private MatchRectTransform m_Match = null!;

    public void Follow(RectTransform selection) {
        m_Match.Target = selection;
    }
}
```

There is no "match once" method: matching is continuous while the component is enabled. To
freeze the mirror in place, disable the component; to detach it entirely, destroy it.

## See also

- [Fadeable and scaleable](fadeable-and-scaleable.md) — the area's animation primitives, often
  used on the same overlay objects this component positions.
