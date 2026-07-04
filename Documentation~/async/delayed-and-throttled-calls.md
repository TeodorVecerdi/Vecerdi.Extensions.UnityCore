---
title: Delayed and throttled calls
description: DelayedCall and ThrottledCall — debouncing and rate-limiting an action with a single field and a single method call.
order: 2
tags: [async, cancellation]
sources:
  - Async/DelayedCall.cs
  - Async/ThrottledCall.cs
---

# Delayed and throttled calls

`DelayedCall` and `ThrottledCall` package the two most common time-based call patterns —
debouncing and throttling — behind one field and one method. Both live in
`Vecerdi.Extensions.UnityCore.Async` and are readonly structs wrapping a private
[`AsyncHandler`](async-handler.md): the delay runs as a `UniTask.Delay` guarded by a handler
scope, so rescheduling or cancelling is the same latest-wins cancellation you get from using
`AsyncHandler` directly, without writing any of the plumbing.

Declare them as initialized fields:

```csharp
using Vecerdi.Extensions.UnityCore.Async;

private readonly DelayedCall m_HideSpinnerDelayedCall = new();
private readonly ThrottledCall m_SeekThrottledCall = new();
```

> [!WARNING]
> The `= new()` matters. Both structs allocate their internal state in field initializers, so a
> `default`-valued `DelayedCall` or `ThrottledCall` (an unassigned field, a `default` expression)
> has no internal state and throws `NullReferenceException` on first use. Always construct them
> explicitly. Copies of a constructed instance share the same internal state, so passing one
> around by value is safe — every copy controls the same pending call.

## DelayedCall: debouncing

`Reschedule(TimeSpan, Action)` cancels whatever call is currently pending and schedules the
action anew after the delay. Call it on every trigger and the action only runs once the triggers
stop arriving for the full delay — the classic debounce. `Cancel()` drops the pending call
without scheduling a replacement.

| Member | Description |
|---|---|
| `Reschedule(TimeSpan delay, Action action)` | Cancels the pending call, if any, and schedules `action` after `delay` |
| `Cancel()` | Cancels the pending call without scheduling anything |

MediaVault's `NotificationManager` uses one to keep a progress spinner from flickering: showing
the spinner is immediate, but hiding it is debounced by 300 ms so that back-to-back "process
finished, process started" transitions never blink it off and on:

```csharp
if (anyProcessNotification) {
    // Show spinner immediately and cancel any pending hide
    m_HideSpinnerDelayedCall.Cancel();
    m_NotificationSpinner.SetActive(true);
} else {
    // Debounce hiding the spinner to prevent flickering
    m_HideSpinnerDelayedCall.Reschedule(TimeSpan.FromMilliseconds(300), () => {
        m_NotificationSpinner.SetActive(false);
    });
}
```

The same shape fits debounced saves, "user stopped typing" triggers, and any other action that
should follow the *last* event of a burst rather than every event.

## ThrottledCall: rate limiting

`Invoke(TimeSpan interval, Action action)` guarantees the action runs at most once per interval,
with both a leading and a trailing edge:

- If the interval has elapsed since the last run (or nothing has run yet), the action fires
  **immediately** and the clock resets — the leading edge.
- Otherwise, if nothing is scheduled yet, a single **trailing** call is scheduled for the moment
  the interval completes.
- While a trailing call is pending, further `Invoke` calls are absorbed: they neither reschedule
  it nor replace its action.

| Member | Description |
|---|---|
| `Invoke(TimeSpan interval, Action action)` | Runs `action` now if the interval has elapsed, otherwise schedules one trailing run |
| `Cancel()` | Cancels a pending trailing call |

Timing uses `Stopwatch` timestamps, not Unity time, so the interval is real wall-clock time and
unaffected by `Time.timeScale` or frame pacing.

Because only the delegate from the *scheduling* call runs on the trailing edge, don't capture
per-event values in the closure — stash the latest value in a field and read it when the action
fires. MediaVault's video progress bar throttles seek events during a drag exactly this way:

```csharp
// Store the latest position; the throttled action reads it at fire time.
m_PendingSeekPosition = normalizedTime;
m_SeekThrottledCall.Invoke(TimeSpan.FromSeconds(0.15f), () => m_Seeked.InvokeEvent(m_PendingSeekPosition));
```

Dragging fires `Invoke` every frame, the seek event fires at most every 150 ms, and the trailing
call ensures the final drag position is never dropped.

> [!NOTE]
> `Cancel()` while a trailing call is pending leaves the throttle's "scheduled" flag set, so
> subsequent `Invoke` calls inside the interval won't schedule a new trailing call. The next
> `Invoke` *after* the interval elapses recovers by firing on the leading edge. In practice,
> reserve `Cancel` for teardown.

## When to reach for AsyncHandler instead

Both structs run a fire-and-forget `Action` on Unity's player loop. The moment the deferred work
is itself async, needs a `CancellationToken`, or must be linked to a lifetime token like
`destroyCancellationToken`, use an [`AsyncHandler`](async-handler.md) field directly — these two
types are convenience wrappers over it, not replacements for it.

## See also

- [AsyncHandler](async-handler.md) — the cancellation manager both structs are built on.
- [Value containers](../utilities/value-containers.md) — `Box<T>`, which `ThrottledCall` uses
  internally to keep mutable timing state inside a readonly struct.
