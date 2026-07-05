---
title: Drawers and inspectors
description: The [Angle] rotary-knob property drawer and the TMP font asset save-lock inspector.
order: 4
tags: [editor]
sources:
  - Editor/Attributes/AngleAttributeDrawer.cs
  - Attributes/AngleAttribute.cs
  - Editor/Editors/FontAssetSaveDisabler.cs
---

# Drawers and inspectors

The package ships two Inspector customizations: a property drawer that turns a `float` field
into a draggable rotary angle knob, and a replacement `TMP_FontAsset` inspector that can lock
TextMesh Pro font assets out of saves. The first is opt-in per field; the second takes over
every TMP font asset inspector automatically.

## The [Angle] drawer

Put `[Angle]` on a serialized `float` field and the Inspector renders it as a rotary knob next
to a regular numeric field, two lines tall:

```csharp
using UnityEngine;
using Vecerdi.Extensions.UnityCore.Attributes;

public class Turret : MonoBehaviour {
    [SerializeField, Angle] private float m_AimDirection;
}
```

Click or drag anywhere inside the knob and the field follows the pointer's direction around
the knob's center, always writing a wrapped value in the `[0, 360)` degree range; the knob's
indicator rotates live as you drag, and highlights while the knob or the field has focus. The
numeric field stays a full-featured Unity float field — you can type any value (including ones
outside `0–360`; typed values are stored as-is), and drag on the field's label to scrub it.

<!-- CAPTURE: An Inspector showing a component with a float field marked [Angle] — e.g. a
     test MonoBehaviour with "[SerializeField, Angle] private float m_AimDirection;" — mid-drag
     so the knob indicator points somewhere diagonal and is highlighted in the active (blue)
     color, with a non-zero value like 135 visible in the float field. Crop to the component's
     Inspector block. -->
![A float field drawn with the Angle knob](images/drawers-and-inspectors-angle-knob.png)

`AngleAttribute` itself is an empty `PropertyAttribute` marker in the runtime assembly
(`Vecerdi.Extensions.UnityCore.Attributes`), so annotating fields adds no editor dependency to
your code; the drawer lives in the editor assembly.

Two implementation details are worth knowing. First, the drawer reflects into internal
`EditorGUI` float-field machinery to host a real Unity float field inside the custom layout —
that is what keeps label-scrubbing and text editing native, but it also couples the drawer to
Unity internals that a Unity upgrade could rename. Second, the knob is drawn from two textures
loaded through [`EditorResource<T>`](editor-resources.md) at
`EditorIcons/AngleAttribute/AngleBackground` and `EditorIcons/AngleAttribute/AngleForeground`.
The package does not ship these textures: the host project must provide them under a folder
labeled `EditorResources` (a common convention is a project's `Assets/Graphics/EditorIcons/`
folder). Without them, the drawer fails during repaint.

## The TMP font asset save lock

TextMesh Pro font assets are constantly re-dirtied by the editor — dynamic atlas updates,
inspector refreshes — so they show up in version control diffs nobody intended to make.
`FontAssetSaveDisabler` replaces the stock `TMP_FontAsset` inspector to give you a switch
against that noise: a **Lock Font Assets** / **Unlock Font Assets** button above the usual
inspector content.

While locked, an `AssetModificationProcessor` silently strips every TMP font asset from each
save operation — `Ctrl+S`, "Save Project", and any scripted save all skip them — and the rest
of the font asset inspector is hidden, leaving only the unlock button. Unlock to make and save
intentional font changes, then lock again.

<!-- CAPTURE: The Inspector for any TMP_FontAsset in the project while fonts are locked —
     showing the "Unlock Font Assets" button with the rest of the inspector hidden below it.
     Crop to the Inspector header plus the button area. -->
![A locked TMP font asset inspector](images/drawers-and-inspectors-font-lock.png)

The lock state is stored in `EditorPrefs` under the key `"TMPFontsLocked"`, which means it is
per-user and machine-wide: one toggle covers every TMP font asset in every project on the
machine, and the state survives editor restarts.

> [!WARNING]
> The lock is global and silent. While it is on, *no* TMP font asset change saves — including
> ones you made on purpose — and there is no warning at save time. If a font edit seems to keep
> reverting, check the lock button first.

## See also

- [Editor resources](editor-resources.md) — the label-based lookup the angle knob's textures
  load through.
