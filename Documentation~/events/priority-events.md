---
title: Priority events
description: PriorityEvent, PriorityEvent<T>, and PriorityEvent<T1,T2> — subscriber ordering, the ISubscribable/IInvokable split, and the [Subscribable] generator.
order: 1
tags: [events]
sources:
  - Core/Events/
  - Core/Notifiable/Notifiable.cs
---

# Priority events

`PriorityEvent`, `PriorityEvent<T>`, and `PriorityEvent<T1, T2>` are the package's replacement
for a raw C# `event Action` field: subscribers register with an explicit priority, and
invocation runs them in that order instead of subscription order. Reach for one whenever two
independent subscribers need a guaranteed relative order — a state controller that must update
before the code reacting to it, or keyboard-shortcut handlers where one context should see the
input before another. All three shapes live in `Vecerdi.Extensions.UnityCore.Events` and share
the same subscription API; they differ only in the delegate they carry (`Action`, `Action<T>`,
`Action<T1, T2>`).

## Subscribing and unsubscribing

```csharp
using UnityEngine;
using Vecerdi.Extensions.UnityCore.Events;

public sealed class ChapterLogger : MonoBehaviour {
    private readonly PriorityEvent<float> m_Seeked = new();

    private void OnEnable() {
        m_Seeked.Subscribe(OnSeeked, priority: 10);
    }

    private void OnDisable() {
        m_Seeked.Unsubscribe(OnSeeked);
    }

    private void OnSeeked(float normalizedPosition) { /* ... */ }
}
```

`Subscribe(TDelegate handler, int priority = 0)` and `Unsubscribe(TDelegate handler)` are the
primitive operations; `ISubscribableBase<TSelf, TDelegate>` (the interface `ISubscribable` and
its generic siblings share) also defines `+`/`-` operators, so the more common idiom — matching
the rest of the codebase, including `Vecerdi.Extensions.UI` — is the symmetric `+=`/`-=` pair
against the `ISubscribable`-typed surface:

```csharp
m_ProgressBar.Seeked += OnSeeked;
// ...
m_ProgressBar.Seeked -= OnSeeked;
```

Priority defaults to `0` when omitted. **Lower priority numbers run first.** Handlers sharing a
priority run in the order they subscribed. Both are guaranteed: each subscription is inserted
after the existing handlers of the same priority, so the list is always in invocation order and
nothing is sorted when the event is raised.

Subscribing the same delegate twice calls it twice per invocation, and `Unsubscribe` removes
every subscription of that delegate.

## The ISubscribable / IInvokable split

`PriorityEvent<T>` implements two interfaces: `ISubscribable<T>` (subscribe, unsubscribe, the
operators) and `IInvokable<T>` (the single `InvokeEvent(T)` method that raises it). A type that
owns a priority event keeps the field private and exposes only the `ISubscribable<T>` half
publicly — callers can listen, but only the owner can fire the event.
[`IReadOnlyNotifiable<T>`](notifiable.md) is a plain example:

```csharp
ISubscribable<T> ValueChanged { get; set; }
```

The setter does nothing; it exists so `+=` and `-=` compile against the property (see
[the generator](#the-subscribable-generator)).

Nothing here stops a caller from casting back to `IInvokable<T>` if they hold a reference to the
concrete `PriorityEvent<T>`, but the split makes the *intended* direction of control obvious at
the API boundary, the same way `IReadOnlyCollection<T>` signals "look, don't mutate."

## Mutating during invocation

Subscribing or unsubscribing while an invocation is in progress — typically from inside a
handler — does not throw, and does not corrupt the invocation. Both operations defer the actual
list mutation until the invocation finishes:

- **Subscribing** during invocation queues the registration; the new handler is not called during
  the in-progress invocation, only on the next one.
- **Unsubscribing** during invocation is deferred the same way, and still lets the
  unsubscribed handler run for the *rest* of the current invocation if it hasn't been reached
  yet — removal only takes effect afterward.

Both go into one queue, which is applied in the order the calls were made when the invocation
returns — in a `finally` block, so also when a handler threw. A handler that subscribes a
delegate and then unsubscribes it therefore leaves it unsubscribed.

A handler may raise the event it is handling. The nested invocation runs over the same handler
list, and the queue is applied only when the outermost invocation returns.

Handler exceptions themselves are not caught: a throwing handler skips every handler after it,
and the exception propagates to whoever called `InvokeEvent`.

The handler list and the queue live on `PriorityEventBase<TDelegate>`, the shared abstract base
the three `PriorityEvent` variants derive from. You'd only touch it directly to author an event
shape for a delegate arity the package doesn't already cover: derive from it and put the loop
over `Handlers` between `EnterInvocation()` and `ExitInvocation()`, the latter in a `finally`
block, the way the three variants do.

## Thread safety

`Subscribe`, `Unsubscribe` and `InvokeEvent` can be called from any thread. The handler list
changes only under an internal lock, and never while an invocation is running on any thread: a
`Subscribe` or `Unsubscribe` made meanwhile is queued, exactly as it is from inside a handler,
and applied when the last running invocation returns. A `Subscribe` from another thread can
therefore return before the handler is registered.

The lock is **not** held while handlers run. A handler can take its own locks or call back into
the event without risking a deadlock, but invocations are not serialized: two threads calling
`InvokeEvent` at the same time run the handlers concurrently. An event that is raised from more
than one thread needs handlers that tolerate that, or a lock of its owner's around the
`InvokeEvent` calls. And while invocations on different threads keep overlapping, queued changes
keep waiting.

None of this comes up for an event that is only raised from one thread, typically the
main/Unity thread.

## The [Subscribable] generator

Hand-writing a public `ISubscribable`-typed property, a backing field, and keeping `InvokeEvent`
private gets repetitive, so the package ships an analyzer/generator,
`Vecerdi.Extensions.UnityCore.Analyzers` (a DLL in the package's `Analyzers/` folder, built from
`Analyzers~/`). Unity applies it to UnityCore and to every assembly that references UnityCore. An
assembly that references only `Vecerdi.Extensions.Core` does not get it: the attribute compiles
there, but no property is generated. Mark a private field
with `[Subscribable]` and the generator adds the public property for you into the same
(necessarily `partial`) class:

```csharp
using UnityEngine;
using Vecerdi.Extensions.UnityCore;
using Vecerdi.Extensions.UnityCore.Events;

public sealed partial class UIButton : MonoBehaviour {
    [Subscribable] private readonly PriorityEvent m_Clicked = new();
    [Subscribable] private readonly PriorityEvent<bool> m_HoverStateChanged = new();

    private void RaiseClicked() => m_Clicked.InvokeEvent();
}
```

generates a public property for each marked field into the same class. For
`m_HoverStateChanged` above, the emitted member is:

```csharp
public ISubscribable<bool> HoverStateChanged { get => m_HoverStateChanged; set { } }
```

The setter is a deliberate no-op, not an oversight: `+=`/`-=` on a property requires both a
getter and a setter (the compiler reads, calls the operator, then writes back), and
`ISubscribableBase`'s `+`/`-` operators already return the same subscribable instance, so the
generated setter just discards that write. Without it, `button.Clicked += OnClicked;` would not
compile against a get-only property.

`SubscribableAttribute` is injected by the generator into any compilation that references the
analyzer — there is no assembly to reference for it, but it lives in the root
`Vecerdi.Extensions.UnityCore` namespace, so consumer files still need that `using`. It targets
fields only and takes one optional named argument, `PropertyName`, to override the default
name:

```csharp
[Subscribable(PropertyName = "ValueChanged")]
private readonly Notifiable<MessageId?> m_Notifiable = new(null);
```

The default name is the field's name with its `m_` prefix stripped. For a `PriorityEvent`-family
field that's the whole rule — `m_Clicked` → `Clicked`, `m_HoverStateChanged` →
`HoverStateChanged`, `m_ValueChanged` → `ValueChanged` (this last one is exactly how
[`Notifiable<T>`](notifiable.md) itself satisfies `INotifiable<T>.ValueChanged`, from its own
`[Subscribable] private readonly PriorityEvent<T> m_ValueChanged` field). For a `Notifiable<T>`
field — which wraps a priority event rather than being one — the default instead appends
`Changed` to the stripped name and forwards the wrapped `Notifiable<T>.ValueChanged`. That's how
the [player stats HUD](../tutorials/player-stats-hud.md) sample's `[Subscribable] private readonly
Notifiable<int> m_Health` field ends up as its `HealthChanged` property; `m_Notifiable`
above would default to `NotifiableChanged` if `MessageStreamingStateProvider` hadn't overridden
it with `PropertyName` to land on a plain `ValueChanged` (matching the `INotifiable<MessageId?>`
it implements).

Every generated property has the same get-plus-no-op-set shape regardless of which case
produced it — including `IReadOnlyNotifiable<T>.ValueChanged`, which is why that interface
declares a setter at all.

The containing type must be declared `partial` for the generator to add members to it; the
analyzer reports a diagnostic (with a code fix) if you forget.

## See also

- [Notifiable](notifiable.md) — the value wrapper built on top of `PriorityEvent<T>` and
  `[Subscribable]`.
