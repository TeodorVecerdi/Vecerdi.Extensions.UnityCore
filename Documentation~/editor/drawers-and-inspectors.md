---
title: Drawers and inspectors
description: The [Angle] rotary-knob property drawer and its UI Toolkit embedding compatibility helper.
order: 4
tags: [editor]
sources:
  - Editor/Attributes/AngleAttributeDrawer.cs
  - Editor/UIToolkit/UIToolkitDrawerCompat.cs
  - Attributes/AngleAttribute.cs
---

# Drawers and inspectors

The package ships one Inspector customization: a property drawer that turns a `float` field
into a draggable rotary angle knob, opt-in per field.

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

The drawer is built entirely from UI Toolkit: the knob is a handful of `VisualElement`s styled
by a stylesheet the package ships in its own `EditorResources`-labeled folder (loaded through
[`EditorResource<T>`](editor-resources.md) as `AngleAttribute/AngleDrawer`), and the numeric
field is a standard `FloatField` bound to the property — there are no textures to provide and
no reliance on internal Unity APIs, so label scrubbing and text editing stay native for free.

The drawer also routes through `UIToolkitDrawerCompat`, a small helper for UI Toolkit drawers
hosted by inspectors that embed them through an IMGUI bridge (notably Odin Inspector). It
compensates for two quirks of such embeddings — `[Header]`/`[Space]` decorators rendering
twice, and field labels never receiving the inspector's aligned label width — by hiding the
embedded duplicate decorator container and adopting labels that no other system aligns. Under
Unity's own inspector both code paths detect a healthy host and stay inert. The helper is
public: any custom `CreatePropertyGUI` drawer built on a `BaseField<T>` can opt in with
`UIToolkitDrawerCompat.ApplyTo(field)`.

## See also

- [Editor resources](editor-resources.md) — the label-based lookup the angle knob's stylesheet
  loads through.
