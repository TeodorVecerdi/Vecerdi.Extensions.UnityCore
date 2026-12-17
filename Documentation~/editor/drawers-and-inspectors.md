---
title: Drawers and inspectors
description: The [Angle] knob for numeric fields, the one-row drawer for OptionalValue fields, and a helper for UI Toolkit drawers in projects that use Odin Inspector.
order: 4
tags: [editor]
sources:
  - Vecerdi.Extensions.UnityCore/Attributes/AngleAttribute.cs
  - Vecerdi.Extensions.UnityCore.Editor/Attributes/AngleAttributeDrawer.cs
  - Vecerdi.Extensions.UnityCore.Editor/Drawers/OptionalValueDrawer.cs
  - Vecerdi.Extensions.UnityCore.Editor/UIToolkit/UIToolkitDrawerCompat.cs
  - Vecerdi.Extensions.UnityCore.Editor/_EditorResources/AngleAttribute/AngleDrawer.uss
  - Vecerdi.Extensions.UnityCore/OptionalValue.cs
---

# Drawers and inspectors

The package has two property drawers. `[Angle]` draws a numeric field with a rotary knob, and
every `OptionalValue<T>` field is drawn as one row with a toggle. Both are built with UI Toolkit.
A small helper, `UIToolkitDrawerCompat`, is available for your own UI Toolkit drawers.

```csharp
using UnityEngine;
using Vecerdi.Extensions.UnityCore;
using Vecerdi.Extensions.UnityCore.Attributes;

public sealed class Turret : MonoBehaviour {
    [SerializeField, Angle] private float m_AimDirection;
    [SerializeField] private OptionalValue<float> m_RangeOverride;
    [SerializeField, Angle] private OptionalValue<float> m_RestDirection;
}
```

## The [Angle] drawer

Put `[Angle]` on a serialized `float`, `double` or integer field. The Inspector draws the field
as the numeric field for its type, with a knob between the label and the number.

- Click or drag inside the knob to set the angle with the left mouse button. The value follows
  the direction from the knob's centre to the pointer.
- `0` points up and the angle grows clockwise. The knob writes values from `0` up to, but not
  including, `360`. On an integer field it writes whole degrees.
- The number is a normal numeric field. You can type any value, including one outside `0` to
  `360`, and it is stored as typed. Dragging the label changes the value as it does for any
  numeric field.
- The knob's indicator shows the current value. It is highlighted while the pointer is over the
  knob, during a drag, and while the numeric field has focus.

![A float field drawn with the Angle knob](images/drawers-and-inspectors-angle-knob.png)

`AngleAttribute` is in the `Vecerdi.Extensions.UnityCore.Attributes` namespace, in the runtime
assembly, so a script that uses it does not reference editor code. The drawer,
`AngleAttributeDrawer`, is in the editor assembly.

`[Angle]` also works on an `OptionalValue<float>` field. The field is then drawn as the
optional's row, described below, with the knob in it.

## The OptionalValue drawer

An [`OptionalValue<T>`](../utilities/value-containers.md) is a value with a flag that says
whether it is set. `OptionalValueDrawer` draws every serialized `OptionalValue<T>` field on one
row, with a toggle for the flag. No attribute is needed.

- **A numeric value** (an integer or floating-point type) is drawn as its own numeric field,
  which carries the row's label. The toggle sits between the label and the number, and dragging
  the label changes the value.
- **Any other value** is drawn as the label, the toggle, and then the value's usual field
  without a label.

While the toggle is off, the value is disabled and cannot be edited. The label keeps its normal
colour.

### Drawing an optional value your own way

A drawer for an attribute is asked to draw the whole field. When the attribute is on an
`OptionalValue<T>` field, the property it receives is the optional, with the toggle's flag and
the value as children. `OptionalValueDrawer` has two
static methods, in the `Vecerdi.Extensions.UnityCore.Editor.Drawers` namespace, that let such a
drawer keep the optional's row and supply only the value's field. The `[Angle]` drawer uses
them.

| Member | Description |
|---|---|
| `IsOptionalValue(SerializedProperty)` | Whether the property is a serialized `OptionalValue<T>` |
| `Create(SerializedProperty, string, Func<SerializedProperty, string, VisualElement>?)` | Builds the row for an optional property with the given label. The optional callback creates the value's field |

The callback receives the value's property and the row's label. It has to return a field that
shows that label as its first child, which every `BaseField<T>` created with a label does.
`Create` then puts the toggle after the label. Without a callback, `Create` builds the row
described above.

```csharp
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Vecerdi.Extensions.UnityCore.Editor;
using Vecerdi.Extensions.UnityCore.Editor.Drawers;

public sealed class PercentAttribute : PropertyAttribute { }

[CustomPropertyDrawer(typeof(PercentAttribute))]
public sealed class PercentAttributeDrawer : PropertyDrawer {
    public override VisualElement CreatePropertyGUI(SerializedProperty property) {
        var label = preferredLabel ?? property.displayName;
        if (OptionalValueDrawer.IsOptionalValue(property)) {
            return OptionalValueDrawer.Create(property, label, static (value, valueLabel) => CreateSlider(value, valueLabel));
        }

        var slider = CreateSlider(property, label);
        slider.AddToClassList(Slider.alignedFieldUssClassName);
        UIToolkitDrawerCompat.ApplyTo(slider);
        return slider;
    }

    private static Slider CreateSlider(SerializedProperty property, string label) {
        return new Slider(label, 0.0f, 1.0f) { bindingPath = property.propertyPath };
    }
}
```

In a real project the attribute goes in a runtime script and the drawer in an editor assembly.

## UIToolkitDrawerCompat

`UIToolkitDrawerCompat` is for projects that use Odin Inspector. Odin shows a UI Toolkit drawer
by hosting a `PropertyField` inside its IMGUI inspector. For a field that has a decorator
attribute, such as `[Header]` or `[Space]`, Odin draws the decorator and the hosted
`PropertyField` builds it a second time. The header then appears twice, and the field's label is
not aligned with the labels around it.

Call `UIToolkitDrawerCompat.ApplyTo(field)` on the element your `CreatePropertyGUI` returns, as
the example above does. When the element is shown, the helper removes the decorators that the
hosted `PropertyField` built. Odin then aligns the field's label and applies its text.

- The class is in the `Vecerdi.Extensions.UnityCore.Editor` namespace.
- In Unity's own inspector the call does nothing, so a drawer can always make it.
- The package does not depend on Odin Inspector. The helper recognises Odin by the type names of
  the elements that host the field.
- The package's own drawers already call it, including the rows built by
  `OptionalValueDrawer.Create`.

## See also

- [Value containers](../utilities/value-containers.md): `OptionalValue<T>` and how to read it in
  code.
- [Editor resources](editor-resources.md): how the `[Angle]` drawer finds its stylesheet.
