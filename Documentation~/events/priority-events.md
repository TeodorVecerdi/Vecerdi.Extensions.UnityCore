---
title: Priority events
description: Events whose handlers run in priority order, how to expose them, and the [Subscribable] generator.
order: 1
tags: [events]
sources:
  - Vecerdi.Extensions.Core/Events/
  - Vecerdi.Extensions.Core/SubscribableAttribute.cs
  - Analyzers~/src/Vecerdi.Extensions.UnityCore.Analyzers/Generators/SubscribablePropertySourceGenerator.cs
---

# Priority events

A priority event is an event whose handlers run in a set order. Each handler subscribes with a
priority, and handlers with a lower number run first. Use one in place of a C# `event` when the
order of two subscribers matters, for example when a controller has to update its state before
other code reacts to the change.

There are three types, one per delegate shape, in the `Vecerdi.Extensions.UnityCore.Events`
namespace:

| Type | Handler |
|---|---|
| `PriorityEvent` | `Action` |
| `PriorityEvent<T>` | `Action<T>` |
| `PriorityEvent<T1, T2>` | `Action<T1, T2>` |

## Declaring and raising an event

The class that owns the event keeps it in a private field and raises it with `InvokeEvent`. It
exposes the event to other code as an `ISubscribable`, which has the methods for subscribing but
not `InvokeEvent`, so only the owner can raise it.

```csharp
using UnityEngine;
using Vecerdi.Extensions.UnityCore.Events;

public sealed class Health : MonoBehaviour {
    private readonly PriorityEvent<int> m_Damaged = new();

    public ISubscribable<int> Damaged => m_Damaged;

    public void TakeDamage(int amount) {
        m_Damaged.InvokeEvent(amount);
    }
}
```

The [`[Subscribable]` generator](#the-subscribable-generator) writes the property for you, and
its version also supports `+=` and `-=`.

## Subscribing

```csharp
health.Damaged.Subscribe(UpdateHealthBar);            // priority 0
health.Damaged.Subscribe(PlayHitSound, priority: 10); // runs after UpdateHealthBar

health.Damaged.Unsubscribe(UpdateHealthBar);
```

- The priority is `0` unless you pass one. Lower numbers run first, and negative numbers are
  allowed.
- Handlers with the same priority run in the order they subscribed.
- A delegate that subscribes twice is called twice. `Unsubscribe` removes every subscription of
  that delegate.
- Unsubscribing a delegate that is not subscribed does nothing.

`+=` and `-=` also work, with priority `0`, on a property that has a setter. The generated
properties have one:

```csharp
health.Damaged += UpdateHealthBar;
health.Damaged -= UpdateHealthBar;
```

## Subscribing and unsubscribing from a handler

A handler can subscribe or unsubscribe while the event is being raised. The change is queued and
applied when the invocation finishes:

- A handler subscribed during an invocation is first called on the next one.
- A handler unsubscribed during an invocation is still called in the current one, if its turn
  has not come yet.
- Queued changes are applied in the order they were made. Subscribing a delegate and then
  unsubscribing it leaves it unsubscribed.

A handler can also raise the event it is handling. The nested invocation calls the same handlers,
and queued changes are applied when the outermost invocation finishes.

## Exceptions

`InvokeEvent` does not catch exceptions. If a handler throws, the handlers after it are not
called and the exception reaches the caller of `InvokeEvent`. Changes queued before the exception
are still applied.

## Threads

`Subscribe`, `Unsubscribe` and `InvokeEvent` can be called from any thread.

While an invocation is running on any thread, a `Subscribe` or `Unsubscribe` from another thread
is queued in the same way as one made from a handler. It returns at once, and the change is
applied when the last running invocation finishes.

Invocations are not serialized. If two threads call `InvokeEvent` at the same time, the handlers
run on both threads at the same time. An event that is raised from more than one thread needs
handlers that are safe to run concurrently, or a lock around the calls to `InvokeEvent`.

## The [Subscribable] generator

The package includes a source generator that writes the public property for an event field. Mark
the field with `[Subscribable]` and declare the class `partial`:

```csharp
using UnityEngine;
using Vecerdi.Extensions.UnityCore;
using Vecerdi.Extensions.UnityCore.Events;

public sealed partial class Health : MonoBehaviour {
    [Subscribable] private readonly PriorityEvent<int> m_Damaged = new();

    public void TakeDamage(int amount) {
        m_Damaged.InvokeEvent(amount);
    }
}
```

The generator adds this property to the class:

```csharp
public ISubscribable<int> Damaged {
    get => m_Damaged;
    set { }
}
```

The empty setter is what makes `health.Damaged += handler` compile. C# turns that statement into
a read, a call to the `+` operator, and a write of the result back to the property, so the
property needs a setter even though there is nothing to store.

### Property names

The property is named after the field, with the prefix removed and the first letter capitalized:

| Field | Property |
|---|---|
| `m_Damaged` | `Damaged` |
| `_damaged` | `Damaged` |
| `damaged` | `Damaged` |

Give the field a prefix or a lower-case first letter. A field whose name is already in property
form, such as `Damaged`, gets no property, and the analyzer reports `VUC0002`. To choose the name
yourself, set `PropertyName`:

```csharp
[Subscribable(PropertyName = "Hit")]
private readonly PriorityEvent<int> m_Damaged = new();
```

### Notifiable fields

`[Subscribable]` also works on a [`Notifiable<T>`](notifiable.md) field, or a field of any type
that implements `IReadOnlyNotifiable<T>`. The property then exposes the field's `ValueChanged`
event, and its default name ends in `Changed`:

```csharp
[Subscribable] private readonly Notifiable<int> m_Health = new(100);

// Generated:
public ISubscribable<int> HealthChanged {
    get => m_Health.ValueChanged;
    set { }
}
```

### Diagnostics

| Id | Reported when |
|---|---|
| `VUC0001` | The class is not `partial`. A code fix adds the keyword |
| `VUC0002` | The name worked out for the property is the same as the field's name. No property is generated |
| `VUC0003` | Another field of the class already generates a property with that name. No property is generated |
| `VUC0005` | The field is neither a priority event nor an `IReadOnlyNotifiable<T>` |

[Analyzers](../editor/analyzers.md) lists everything else the bundled analyzer does.

### Which assemblies get the generator

Unity runs the generator on the `Vecerdi.Extensions.Core` assembly and on every assembly that
references it. `PriorityEvent`, `Notifiable<T>` and `ISubscribable` are all in that assembly, so
any assembly that can declare a `[Subscribable]` field gets the generator.

## Other delegate shapes

The three event types derive from `PriorityEventBase<TDelegate>`, which holds the handler list
and the queue. To make an event for another delegate type, derive from it and write the method
that raises the event. Call `EnterInvocation()` before the loop over `Handlers` and
`ExitInvocation()` after it, in a `finally` block:

```csharp
using System;
using Vecerdi.Extensions.UnityCore.Events;

public sealed class PriorityEvent<T1, T2, T3> : PriorityEventBase<Action<T1, T2, T3>> {
    public void InvokeEvent(T1 arg1, T2 arg2, T3 arg3) {
        EnterInvocation();
        try {
            for (var i = 0; i < Handlers.Count; i++) {
                Handlers[i].Delegate(arg1, arg2, arg3);
            }
        } finally {
            ExitInvocation();
        }
    }
}
```

## See also

- [Notifiable](notifiable.md): a value that raises a priority event when it changes.
