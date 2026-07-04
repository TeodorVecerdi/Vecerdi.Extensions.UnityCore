---
title: Value containers
description: Box, a mutable reference cell for readonly contexts, and OptionalValue, a serializable Inspector-toggleable optional.
order: 3
tags: [utilities]
sources:
  - Box.cs
  - OptionalValue.cs
---

# Value containers

Two tiny wrappers in the `Vecerdi.Extensions.UnityCore` root namespace solve two unrelated
"I need a value, but with a twist" problems. `Box<T>` puts a value behind a reference so it can
be mutated from places where the value itself couldn't be. `OptionalValue<T>` pairs a value
with an on/off flag so an Inspector field can be present but disabled.

## Box&lt;T&gt;

`Box<T>` is a mutable reference cell: a class holding a single get/set `Value` property, with
an implicit conversion back to `T` and a `ToString` that delegates to the value (printing
`"null"` for a null value). That is the entire surface — its usefulness is in *being a class*.

Its niche is giving mutable state to things that can't otherwise have it, most notably
`readonly struct`s. The struct's fields must be readonly, but a readonly field of type `Box<T>`
still permits `box.Value = ...` — the reference is fixed, the cell's content isn't. The
package's own [`ThrottledCall`](../async/delayed-and-throttled-calls.md) is the canonical
example: a `readonly struct` that tracks its last invocation time and pending-schedule flag in
a `Box<long>` and a `Box<bool>`:

```csharp
using Vecerdi.Extensions.UnityCore;

public readonly struct InvocationTracker() {
    private readonly Box<long> m_CallCount = new(0);

    public void RecordCall() => m_CallCount.Value++; // fine: the field is readonly, the cell is not
}
```

The same property makes a box handy for sharing one mutable slot between a method and the
lambdas or async continuations it spawns, when a `ref` local can't cross that boundary.

Because boxes have reference semantics, copies of a struct containing one share the same cell —
which is exactly what `ThrottledCall` relies on, and exactly what will surprise you if you
expected value semantics. Each `Box<T>` is also one small heap allocation; it is a deliberate
trade, not a free abstraction.

## OptionalValue&lt;T&gt;

`OptionalValue<T>` is a serializable struct pairing a `T` with an `Enabled` flag, designed to
be *configured in the Inspector*: it renders as a checkbox followed by the value field on a
single line (via Odin's `InlineProperty` and a `HorizontalGroup`), and the value field is
greyed out until the checkbox is ticked (`EnableIf`). Use it for component settings that are
"off unless ticked" — an optional override duration, an optional color, an optional cap:

```csharp
using UnityEngine;
using Vecerdi.Extensions.UnityCore;

public class ScrollSettings : MonoBehaviour {
    [SerializeField] private OptionalValue<float> m_SpeedOverride;

    public float ResolveSpeed(float defaultSpeed) {
        return m_SpeedOverride.GetValueOrDefault(defaultSpeed);
    }
}
```

<!-- CAPTURE: The Inspector showing a component with an OptionalValue<float> field in both
     states: one instance with the checkbox unticked (value field greyed out) and one with it
     ticked (value field editable, a value entered). Crop to the two field rows. -->
![An OptionalValue field in the Inspector, disabled and enabled](images/value-containers-optional-value.png)

In code, the surface is:

| Member | Description |
|---|---|
| `Value` | The wrapped value, get and set, regardless of `Enabled` |
| `Enabled` | Whether the optional is on |
| `GetValueOrDefault(T? defaultValue = default)` | The value when enabled, otherwise `defaultValue` |

Note that `Value` does not consult `Enabled` — reading it on a disabled optional returns
whatever is stored. `GetValueOrDefault` is the read that respects the flag, so prefer it at
consumption sites.

Assigning a plain `T` to an `OptionalValue<T>` works through an implicit conversion and sets
`Enabled` to `true` — assigning a value means you want it on. The constructor
(`new OptionalValue<T>(value, enabled)`) defaults `enabled` to `false`, matching the
"off unless ticked" framing for fields initialized in code.

## See also

- [Delayed and throttled calls](../async/delayed-and-throttled-calls.md) — `ThrottledCall`,
  the readonly struct built around `Box<T>` cells.
