---
title: Notifiable
description: Notifiable<T> — a value wrapper that raises a priority event when the value changes, with equality-checked no-ops and read-only exposure.
order: 2
tags: [events]
sources:
  - Core/Notifiable/
---

# Notifiable

`Notifiable<T>` is a value wrapper that raises change notifications: set `Value` and every
subscriber hears about it, set it to something equal to what's already there and nothing
happens. It's the package's smallest unit of observable state — one value, one event — and the
building block behind properties like a switch group's selection or the keyboard-shortcut
system's enabled flag. It lives in `Vecerdi.Extensions.UnityCore.Notifiable` and is built
directly on a [priority event](priority-events.md): `ValueChanged` is an `ISubscribable<T>`,
so subscriptions take priorities and the `+=`/`-=` operators work as usual.

```csharp
using Vecerdi.Extensions.UnityCore.Notifiable;

var volume = new Notifiable<float>(1.0f);

volume.ValueChanged += OnVolumeChanged;

volume.Value = 0.5f; // subscribers run with 0.5f
volume.Value = 0.5f; // equal to the current value — no notification

void OnVolumeChanged(float value) { /* ... */ }
```

The constructor takes the initial value; there is no parameterless overload, so a notifiable is
never in an "unset" state. For nullable wrapped types, start it at `null` explicitly:
`new Notifiable<int?>(null)`.

## The surface

| Member | Description |
|---|---|
| `Value` | Get the current value; set it to notify subscribers if it changed |
| `ValueChanged` | The change event, as `ISubscribable<T>`; handlers receive the new value |
| `SetValueWithoutNotify(T)` | Change the value silently — no equality check, no notification |
| `SetValueAndForceNotify(T)` | Change the value and notify unconditionally, even if it's equal |

The three write paths differ only in when subscribers run. The `Value` setter is the default:
it compares first and returns without doing anything when the incoming value equals the current
one. `SetValueWithoutNotify` is for reflecting a change that subscribers must not react to —
the classic case is breaking a feedback loop, where updating a UI control from code would
otherwise re-trigger the handler that updates the control. `SetValueAndForceNotify` is the
opposite: push a notification even though the value may not have changed, for example to
re-run subscribers after something *inside* a mutable value changed (see the equality caveat
below).

## Equality semantics

The `Value` setter decides "did it change?" with this check:

```csharp
if (m_Value?.Equals(value) ?? value is null) {
    return;
}
```

Spelled out: when the current value is non-null, it's `Equals` that decides — whatever equality
the wrapped type implements, so a `record` or a type with a custom `Equals` compares by value,
and everything else by reference. When the current value is null, only an incoming null is
considered equal (null to null is a no-op; null to anything else notifies).

> [!WARNING]
> `Equals` cannot see mutation. If you hold a mutable object, change its fields, and assign the
> *same reference* back to `Value`, the setter sees an equal value and skips the notification
> entirely. Either assign a fresh instance or use `SetValueAndForceNotify` when subscribers need
> to re-read a mutated value.

Notifications fire synchronously, inside the setter, with the new value as the argument —
`Value` already returns the new value by the time handlers run. There is no "old value"
parameter; if a subscriber needs the previous value, it has to remember it.

## INotifiable and IReadOnlyNotifiable

The interfaces split read/write access the same way [`ISubscribable`/`IInvokable`](priority-events.md#the-isubscribable--iinvokable-split)
split subscribe/invoke:

| Interface | Adds |
|---|---|
| `IReadOnlyNotifiable<T>` | `Value` (get only) and `ValueChanged` |
| `INotifiable<T>` | Settable `Value` and `SetValueWithoutNotify` |

Expose the read-only interface upward: a service that owns a piece of state hands out
`IReadOnlyNotifiable<T>` (or just the `ISubscribable<T>` if callers only ever subscribe), keeps
`Notifiable<T>` — or `INotifiable<T>` — for itself, and remains the only code that can write.
Callers get a live, subscribable view of the state without a path to mutate it.

> [!NOTE]
> `IReadOnlyNotifiable<T>.ValueChanged` is declared `{ get; set; }` even though setting it does
> nothing. That's the shape the `[Subscribable]` generator emits — a no-op setter so that the
> `+=`/`-=` operators compile — and the interface matches it. `Notifiable<T>` itself writes the
> same property out by hand, since the generator is not applied to the assembly it lives in. See
> [the generator section](priority-events.md#the-subscribable-generator) for why.

`SetValueAndForceNotify` is defined on `Notifiable<T>` itself, not on `INotifiable<T>` — code
that needs to force-notify must hold the concrete type.

## Composing with [Subscribable]

Like a raw priority event, a notifiable is usually a private field with a generated public
surface. A quest tracker's active-quest state is the pattern end to end — a service implements
`INotifiable<T>` by delegating to an internal `Notifiable<T>` and letting the generator produce
the `ValueChanged` property:

```csharp
using Vecerdi.Extensions.UnityCore;
using Vecerdi.Extensions.UnityCore.Notifiable;

internal sealed partial class QuestTrackerService : IQuestTrackerService, INotifiable<QuestId?> {
    [Subscribable(PropertyName = "ValueChanged")]
    private readonly Notifiable<QuestId?> m_Notifiable = new(null);

    public QuestId? Value {
        get => m_Notifiable.Value;
        set => m_Notifiable.Value = value;
    }

    public void SetValueWithoutNotify(QuestId? value) {
        m_Notifiable.SetValueWithoutNotify(value);
    }
}
```

The `PropertyName` override is needed because the default name for a `Notifiable<T>` field
appends `Changed` to the stripped field name (`m_Notifiable` → `NotifiableChanged`), which
wouldn't match the interface. The [priority events](priority-events.md#the-subscribable-generator)
article covers the naming rules in full.

## See also

- [Priority events](priority-events.md) — the event type underneath `ValueChanged`, ordering,
  and the `[Subscribable]` generator.
