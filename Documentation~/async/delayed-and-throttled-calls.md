---
title: Delayed and throttled calls
description: DelayedCall and ThrottledCall — debouncing and rate-limiting an action with a single field and a single method call.
order: 2
tags: [async, cancellation]
sources:
  - Core/Async/DelayedCall.cs
  - Core/Async/ThrottledCall.cs
---

# Delayed and throttled calls

`DelayedCall` and `ThrottledCall` package the two most common time-based call patterns —
debouncing and throttling — behind one field and one method. Both live in
`Vecerdi.Extensions.UnityCore.Async` and are small classes wrapping a private
[`AsyncHandler`](async-handler.md): the delay runs as a `Task.Delay` guarded by a handler
scope, so rescheduling or cancelling is the same latest-wins cancellation you get from using
`AsyncHandler` directly, without writing any of the plumbing. They need nothing from the engine
(the assembly is `Vecerdi.Extensions.Core`), so engine-free code can use them too.

Create one per call you want to control and keep it in a field:

```csharp
using Vecerdi.Extensions.UnityCore.Async;

private readonly DelayedCall m_HideSpinnerDelayedCall = new();
private readonly ThrottledCall m_SeekThrottledCall = new();
```

> [!IMPORTANT]
> Call `Reschedule` and `Invoke` from a thread that has a `SynchronizationContext`, which in Unity
> means the main thread. The deferred action runs on that same context, so it never lands on a
> thread-pool thread; without one there is nowhere to come back to, and both methods throw
> `InvalidOperationException` instead of running the action elsewhere.

The delay is real wall-clock time, unaffected by `Time.timeScale` or frame pacing. If the action
throws when it runs after a delay, the exception is logged (through `Loggers`) and the call object
stays usable.

## DelayedCall: debouncing

`Reschedule(TimeSpan, Action)` cancels whatever call is currently pending and schedules the
action anew after the delay. Call it on every trigger and the action only runs once the triggers
stop arriving for the full delay — the classic debounce. `Cancel()` drops the pending call
without scheduling a replacement.

| Member | Description |
|---|---|
| `Reschedule(TimeSpan delay, Action action)` | Cancels the pending call, if any, and schedules `action` after `delay` |
| `Cancel()` | Cancels the pending call without scheduling anything |

A loading-spinner controller can use one to keep the spinner from flickering: showing it is
immediate, but hiding it is debounced by 300 ms so that back-to-back "task finished, task
started" transitions never blink it off and on:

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

Because only the delegate from the *scheduling* call runs on the trailing edge, don't capture
per-event values in the closure — stash the latest value in a field and read it when the action
fires. A replay scrubber throttles seek events during a drag exactly this way:

```csharp
// Store the latest position; the throttled action reads it at fire time.
m_PendingSeekPosition = normalizedTime;
m_SeekThrottledCall.Invoke(TimeSpan.FromSeconds(0.15f), () => m_Seeked.InvokeEvent(m_PendingSeekPosition));
```

Dragging fires `Invoke` every frame, the seek event fires at most every 150 ms, and the trailing
call ensures the final drag position is never dropped.

## When to reach for AsyncHandler instead

Both run a fire-and-forget `Action`. The moment the deferred work
is itself async, needs a `CancellationToken`, or must be linked to a lifetime token like
`destroyCancellationToken`, use an [`AsyncHandler`](async-handler.md) field directly — these two
types are convenience wrappers over it, not replacements for it.

## See also

- [AsyncHandler](async-handler.md) — the cancellation manager both are built on.
