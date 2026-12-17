---
title: Delayed and throttled calls
description: DelayedCall runs an action after a delay that restarts on every call. ThrottledCall runs an action at most once per interval.
order: 2
tags: [async, cancellation]
sources:
  - Vecerdi.Extensions.Core/Async/DelayedCall.cs
  - Vecerdi.Extensions.Core/Async/ThrottledCall.cs
---

# Delayed and throttled calls

`DelayedCall` and `ThrottledCall` control how often an action runs when its trigger fires many
times in a row.

- A `DelayedCall` runs the action once, after the triggers have stopped for a given delay
  (debouncing). Use it for work that should follow the last event of a burst, such as saving a
  setting after the user stops dragging a slider.
- A `ThrottledCall` runs the action at once, then at most once per interval while the triggers
  continue (throttling). Use it for work that should keep up with a stream of events at a limited
  rate, such as applying the slider's value while it is dragged.

Both are in the `Vecerdi.Extensions.UnityCore.Async` namespace, in the `Vecerdi.Extensions.Core`
assembly. Create one object per action and keep it in a field:

```csharp
using System;
using UnityEngine;
using Vecerdi.Extensions.UnityCore.Async;

public sealed class VolumeSetting : MonoBehaviour {
    private readonly ThrottledCall m_ApplyCall = new();
    private readonly DelayedCall m_SaveCall = new();
    private float m_Volume = 1.0f;

    // Called by the slider on every change.
    public void OnSliderChanged(float value) {
        m_Volume = value;
        m_ApplyCall.Invoke(TimeSpan.FromSeconds(0.1), Apply);
        m_SaveCall.Reschedule(TimeSpan.FromSeconds(0.5), Save);
    }

    private void OnDisable() {
        m_ApplyCall.Cancel();
        m_SaveCall.Cancel();
    }

    private void Apply() {
        AudioListener.volume = m_Volume;
    }

    private void Save() {
        PlayerPrefs.SetFloat("volume", m_Volume);
    }
}
```

While the slider is dragged, `Apply` runs at most every 0.1 seconds. `Save` runs once, half a
second after the last change.

## Rules for both

- **Thread.** `Reschedule` and `Invoke` throw `InvalidOperationException` when the calling thread
  has no `SynchronizationContext`. In Unity, call them from the main thread. A deferred action
  runs on the context that was current when it was scheduled.
- **Time.** The delay is real time. `Time.timeScale` does not affect it.
- **Lifetime.** A pending action is not tied to any object. It still runs after the component
  that scheduled it is disabled or destroyed, unless you call `Cancel()`.
- **Exceptions.** If a deferred action throws, the exception is logged as an error (see
  [logging](../utilities/logging.md)) and the object can be used again.
- **Thread safety.** Neither type is thread-safe. Use each object from one thread.

## DelayedCall

| Member | Description |
|---|---|
| `Reschedule(TimeSpan delay, Action action)` | Cancels the pending action, if there is one, and schedules `action` to run after `delay`. With a delay of zero the action runs before `Reschedule` returns. Throws `ArgumentOutOfRangeException` for a negative delay |
| `Cancel()` | Cancels the pending action. Does nothing if there is none |

At most one action is pending at a time. Each call to `Reschedule` replaces both the delay and
the action, so the action that runs is the one from the last call.

## ThrottledCall

| Member | Description |
|---|---|
| `Invoke(TimeSpan interval, Action action)` | Runs `action` now if `interval` has passed since the last run. Otherwise schedules one run for when the interval ends |
| `Cancel()` | Cancels the scheduled run. Does nothing if there is none |

`Invoke` does one of three things:

- **Runs the action now.** This happens on the first call, and whenever at least `interval` has
  passed since the action last ran. The action runs before `Invoke` returns. A run that is still
  scheduled is cancelled.
- **Schedules a run.** If less than `interval` has passed and nothing is scheduled, the action is
  scheduled to run when the interval ends.
- **Nothing.** If less than `interval` has passed and a run is already scheduled, the call is
  ignored. The scheduled run keeps the action it was scheduled with.

The scheduled run means that the last event of a burst is not lost: the action runs once more
after the burst ends.

> [!WARNING]
> A scheduled run uses the delegate from the call that scheduled it. Delegates passed by later
> calls are dropped. If the action depends on the latest value, store the value in a field and
> read the field in the action, as `m_Volume` is read in the example. Do not capture the value in
> a lambda.

An exception thrown by the action is caught and logged as an error, whether the run was
immediate or scheduled. The run still counts as the last run.

`Cancel()` does not reset the time of the last run. An `Invoke` soon after `Cancel()` still waits
for the rest of the interval.

## Limits

Both types take an `Action` and offer no `CancellationToken`. For asynchronous work, or work that
has to stop with a token such as `destroyCancellationToken`, use an
[`AsyncHandler`](async-handler.md).

## See also

- [AsyncHandler](async-handler.md): cancelling the previous run of an async operation when a new
  run starts.
- [Logging](../utilities/logging.md): where the logged exceptions go.
- [Debounced search](../tutorials/debounced-search.md): a tutorial that uses `DelayedCall` with
  an `AsyncHandler` for a search field.
