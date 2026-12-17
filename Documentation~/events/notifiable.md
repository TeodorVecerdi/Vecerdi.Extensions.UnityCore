---
title: Notifiable
description: Notifiable<T>, a value that raises a priority event when it changes.
order: 2
tags: [events]
sources:
  - Vecerdi.Extensions.Core/Notifiable/
---

# Notifiable

A `Notifiable<T>` holds one value and raises an event when the value changes. Setting it to a
value equal to the current one does nothing. Use it for a piece of state that other code needs to
follow, such as a selected item or a volume setting.

It is in the `Vecerdi.Extensions.UnityCore.Notifiable` namespace. Its `ValueChanged` event is a
[priority event](priority-events.md), so handlers can subscribe with a priority.

```csharp
using Vecerdi.Extensions.UnityCore.Notifiable;

var volume = new Notifiable<float>(1.0f);

volume.ValueChanged += OnVolumeChanged;

volume.Value = 0.5f; // calls OnVolumeChanged(0.5f)
volume.Value = 0.5f; // same value, no call

void OnVolumeChanged(float value) { /* ... */ }
```

The constructor takes the initial value. For a nullable type, pass `null`:
`new Notifiable<int?>(null)`.

## Members

| Member | Description |
|---|---|
| `Value` | The current value. Setting it raises `ValueChanged` if the new value is different |
| `ValueChanged` | The event, as an `ISubscribable<T>`. Handlers receive the new value |
| `SetValueWithoutNotify(T)` | Sets the value and does not raise the event |
| `SetValueAndForceNotify(T)` | Sets the value and raises the event, even if the value is the same |

Use `SetValueWithoutNotify` when the handlers must not react to a change. A common case is
updating a control from code, where the control's own handler would otherwise write the value
back.

Use `SetValueAndForceNotify` when the handlers have to run although the value compares equal, as
described below.

## When a value counts as changed

The `Value` setter compares the new value to the current one with `Equals`. A record, or a type
that overrides `Equals`, is compared by its contents. Other classes are compared by reference.
`null` equals only `null`.

> [!WARNING]
> If the value is a mutable object and you change one of its fields, then assign the same object
> to `Value` again, the setter sees an equal value and the event is not raised. Assign a new
> object, or call `SetValueAndForceNotify`.

Handlers are called inside the setter, after the value is stored, so `Value` already returns the
new value when they run. Handlers receive only the new value. A handler that needs the previous
one has to keep it.

## Interfaces

| Interface | Members |
|---|---|
| `IReadOnlyNotifiable<T>` | `Value` (get only) and `ValueChanged` |
| `INotifiable<T>` | Adds the `Value` setter, `SetValueWithoutNotify` and `SetValueAndForceNotify` |

A class that owns a piece of state can keep the `Notifiable<T>` to itself and give other code an
`IReadOnlyNotifiable<T>`. Other code can then read the value and subscribe to changes, but cannot
set it.

> [!NOTE]
> `ValueChanged` is declared with a setter that does nothing. `+=` and `-=` need a setter to
> compile; [the generator section](priority-events.md#the-subscribable-generator) explains why.

## With [Subscribable]

`[Subscribable]` on a `Notifiable<T>` field generates a property for its `ValueChanged` event.
The property is named after the field, with `Changed` added:

```csharp
using UnityEngine;
using Vecerdi.Extensions.UnityCore;
using Vecerdi.Extensions.UnityCore.Notifiable;

public sealed partial class PlayerStats : MonoBehaviour {
    [Subscribable] private readonly Notifiable<int> m_Health = new(100);

    public int Health => m_Health.Value;

    public void TakeDamage(int amount) {
        m_Health.Value -= amount;
    }
}

// Elsewhere:
stats.HealthChanged += OnHealthChanged;
```

A class that implements `INotifiable<T>` itself can forward to a `Notifiable<T>` field. The
interface's event is called `ValueChanged`, so the property name is set with `PropertyName`:

```csharp
using Vecerdi.Extensions.UnityCore;
using Vecerdi.Extensions.UnityCore.Notifiable;

public sealed partial class QuestTracker : INotifiable<QuestId?> {
    [Subscribable(PropertyName = "ValueChanged")]
    private readonly Notifiable<QuestId?> m_ActiveQuest = new(null);

    public QuestId? Value {
        get => m_ActiveQuest.Value;
        set => m_ActiveQuest.Value = value;
    }

    public void SetValueWithoutNotify(QuestId? value) => m_ActiveQuest.SetValueWithoutNotify(value);
    public void SetValueAndForceNotify(QuestId? value) => m_ActiveQuest.SetValueAndForceNotify(value);
}
```

## See also

- [Priority events](priority-events.md): the event type behind `ValueChanged`, and the
  `[Subscribable]` generator.
