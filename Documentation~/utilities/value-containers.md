---
title: Value containers
description: Box<T>, a class that holds one value, and OptionalValue<T>, a serialized value with an on/off toggle in the Inspector.
order: 3
tags: [utilities]
sources:
  - Core/Box.cs
  - OptionalValue.cs
  - Editor/Drawers/OptionalValueDrawer.cs
  - Editor/Attributes/AngleAttributeDrawer.cs
---

# Value containers

This page covers two small generic wrappers. `Box<T>` is a class that holds one value, for when
several places need to read and change the same value. `OptionalValue<T>` is a serializable
struct that holds a value and a flag saying whether the value is in use, for settings that can
be switched off in the Inspector.

Both are in the `Vecerdi.Extensions.UnityCore` namespace.

## Box&lt;T&gt;

A `Box<T>` is a class with one property, `Value`. Every holder of the same box sees the same
value, and any of them can change it. Use it when a value type has to be shared, for example
between a method and a lambda it creates, or to give a `readonly struct` a value it can change:

```csharp
using Vecerdi.Extensions.UnityCore;

public readonly struct HitCounter {
    private readonly Box<int> m_Hits;

    public HitCounter(int initialHits) {
        m_Hits = new Box<int>(initialHits);
    }

    public int Hits => m_Hits.Value;

    public void RecordHit() {
        m_Hits.Value++;
    }
}
```

The field is read-only, but the value inside the box is not. Copies of a `HitCounter` hold the
same box, so a hit recorded through one copy shows in all of them.

| Member | Description |
|---|---|
| `Box(T)` | Creates a box that holds the given value |
| `Value` | Gets or sets the value |
| Implicit conversion to `T` | Returns `Value`, so a box can be passed where a `T` is expected |
| `ToString()` | Returns the value's `ToString()`, or `"null"` if the value is `null` |

There is no conversion from `T` to `Box<T>`. Create a box with `new`. Each box is one heap
allocation.

## OptionalValue&lt;T&gt;

An `OptionalValue<T>` holds a value and an `Enabled` flag. Use it as a serialized field for a
setting that is off unless someone turns it on, such as an override or a limit:

```csharp
using UnityEngine;
using Vecerdi.Extensions.UnityCore;

public sealed class Projectile : MonoBehaviour {
    [SerializeField] private OptionalValue<float> m_MaxLifetime;

    public float ResolveLifetime(float defaultLifetime) {
        return m_MaxLifetime.GetValueOrDefault(defaultLifetime);
    }
}
```

`T` has to be a type that Unity can serialize.

<!-- CAPTURE: The Inspector showing a component with an OptionalValue<float> field in both
     states: one instance with the checkbox unticked (value field greyed out) and one with it
     ticked (value field editable, a value entered). Crop to the two field rows. -->
![An OptionalValue field in the Inspector, disabled and enabled](images/value-containers-optional-value.png)

### In the Inspector

The field is drawn on one row: the label, a toggle, and the value. The value is disabled while
the toggle is off, and it keeps what was entered.

For a numeric `T`, the row is the value's own numeric field, with the toggle between the label
and the input. Dragging the label changes the value, as it does for a plain numeric field. The
label does not respond to dragging while the toggle is off.

`[Angle]` on an `OptionalValue<float>` field draws the value with the angle knob. The attribute
is in the `Vecerdi.Extensions.UnityCore.Attributes` namespace:

```csharp
[SerializeField, Angle] private OptionalValue<float> m_SpreadAngle;
```

### In code

| Member | Description |
|---|---|
| `OptionalValue(T value, bool enabled = false)` | Creates an optional with the given value. It is disabled unless `enabled` is `true` |
| `Value` | Gets or sets the value. It does not depend on `Enabled` |
| `Enabled` | Gets or sets whether the value is in use |
| `GetValueOrDefault(T? defaultValue = default)` | Returns `Value` if `Enabled` is `true`, otherwise `defaultValue` |
| Implicit conversion from `T` | Creates an enabled optional with that value |

Read the value with `GetValueOrDefault`, or check `Enabled` first. `Value` returns what is
stored even when the optional is disabled.

```csharp
OptionalValue<float> lifetime = 5.0f;         // enabled, 5
var off = new OptionalValue<float>(5.0f);     // disabled, value kept at 5
var none = default(OptionalValue<float>);     // disabled, 0

lifetime.GetValueOrDefault(2.0f);             // 5
off.GetValueOrDefault(2.0f);                  // 2
```

`OptionalValue<T>` is a struct. Setting `Value` or `Enabled` on a copy does not change the field
the copy came from.

## See also

- [Drawers and inspectors](../editor/drawers-and-inspectors.md): the `[Angle]` attribute and its
  drawer.
- [Notifiable](../events/notifiable.md): a value that raises an event when it changes.
