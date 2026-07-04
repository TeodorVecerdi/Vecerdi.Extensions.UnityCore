---
title: Priority events
description: PriorityEvent, PriorityEvent<T>, and PriorityEvent<T1,T2> — subscriber ordering, the ISubscribable/IInvokable split, and the [Subscribable] generator.
order: 1
tags: [events]
sources:
  - Events/
  - Notifiable/Notifiable.cs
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
priority invoke in the order they subscribed, as verified by the test suite — though this falls
out of the current sort implementation rather than being a documented stability guarantee, so
don't rely on it for handlers whose relative order matters more than "before/after this other
priority tier."

## The ISubscribable / IInvokable split

`PriorityEvent<T>` implements two interfaces: `ISubscribable<T>` (subscribe, unsubscribe, the
operators) and `IInvokable<T>` (the single `InvokeEvent(T)` method that raises it). A type that
owns a priority event keeps the field private and exposes only the `ISubscribable<T>` half
publicly — callers can listen, but only the owner can fire the event. `IKeyboardShortcutsProvider`
is a plain example:

```csharp
ISubscribable<bool> EnabledStateChanged { get; }
```

Nothing here stops a caller from casting back to `IInvokable<T>` if they hold a reference to the
concrete `PriorityEvent<T>`, but the split makes the *intended* direction of control obvious at
the API boundary, the same way `IReadOnlyCollection<T>` signals "look, don't mutate."

## Mutating during invocation

Subscribing or unsubscribing while an invocation is in progress — typically from inside a
handler — does not throw, and does not corrupt the invocation. Both operations defer the actual
list mutation until the invocation finishes:

- **Subscribing** during invocation logs `Debug.LogWarning("Subscribing to an event while it is
  being invoked")` and queues the registration; the new handler is not called during the
  in-progress invocation, only on the next one.
- **Unsubscribing** during invocation defers silently (no warning) and still lets the
  unsubscribed handler run for the *rest* of the current invocation if it hasn't been reached
  yet — removal only takes effect afterward.

Both are implemented the same way: they hook the protected `InvokeFinished` event (raised once,
in a `finally` block, right after `IsInvoking` is cleared — so it still fires if a handler threw)
and apply the queued add/remove when it fires. Handler exceptions themselves are not caught:
a throwing handler skips every handler after it, and the exception propagates to whoever called
`InvokeEvent`. `InvokeFinished` and the rest of the deferral
machinery live on `PriorityEventBase<TDelegate>`, the shared abstract base the three
`PriorityEvent` variants derive from; you'd only touch it directly if you were authoring a new
event shape for a delegate arity the package doesn't already cover.

## Thread safety

`InvokeEvent` takes a lock on the internal handler list for the duration of sorting and
iterating. That serializes concurrent *invocations* — two threads calling `InvokeEvent` at the
same time won't interleave their iteration of the same list — and it's reentrant-safe for the
subscribe/unsubscribe-from-within-a-handler case described above, since that happens on the
thread already holding the lock.

What it does **not** do is protect `Subscribe`/`Unsubscribe` from a *different* thread than the
one currently invoking: those methods never take the lock themselves. Calling `Subscribe` from
a background thread while another thread is mid-`InvokeEvent` races with the handler list and
with the `IsInvoking` check. Treat priority events the same as the rest of the package's
non-thread-safe types — own them from a single thread (typically the main/Unity thread) — and
don't read the lock as a general-purpose synchronization guarantee.

## The [Subscribable] generator

Hand-writing a public `ISubscribable`-typed property, a backing field, and keeping `InvokeEvent`
private gets repetitive, so the package ships a companion analyzer/generator package,
`Vecerdi.Extensions.UnityCore.Analyzers` (in this project, a DLL under
`Assets/External/Libraries/Vecerdi.Extensions.UnityCore.Analyzers.1.5.0/`). Mark a private field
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
`SimpleKeyboardShortcutsProvider`'s `[Subscribable] private readonly Notifiable<bool>
m_EnabledState` field ends up as the `EnabledStateChanged` property shown earlier; `m_Notifiable`
above would default to `NotifiableChanged` if `MessageStreamingStateProvider` hadn't overridden
it with `PropertyName` to land on a plain `ValueChanged` (matching the `INotifiable<MessageId?>`
it implements).

Every generated property has the same get-plus-no-op-set shape regardless of which case
produced it — including `IReadOnlyNotifiable<T>.ValueChanged`, which is why that interface
declares a setter at all.

The containing type must be declared `partial` for the generator to add members to it; the
analyzer package reports a diagnostic (with a code fix) if you forget. The same package also
ships an unrelated Roslyn analyzer for LitMotion's `MotionHandle` — "the companion analyzer
package" covers more than just `[Subscribable]`, but this is the part that matters for events.

## See also

- [Notifiable](notifiable.md) — the value wrapper built on top of `PriorityEvent<T>` and
  `[Subscribable]`.
