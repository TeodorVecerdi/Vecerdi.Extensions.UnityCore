---
title: AsyncHandler
description: A latest-wins cancellation manager — starting new async work cancels whatever it was tracking before.
order: 1
tags: [async, cancellation]
sources:
  - Async/AsyncHandler.cs
---

# AsyncHandler

`AsyncHandler` solves a narrow, recurring problem: a controller kicks off async work — a search,
a page load, an animation — and the same trigger can fire again before the first run finishes.
Without cancellation, both runs race to write their results and the older one can win. `AsyncHandler`
keeps track of *one* in-flight run at a time; asking it for a new one cancels whatever it was
already tracking. It lives in `Vecerdi.Extensions.UnityCore.Async`.

```csharp
using Vecerdi.Extensions.UnityCore.Async;

private readonly AsyncHandler m_SearchHandler = new();
```

## Starting a scope

`Create()` returns a `Scope` — a disposable that owns a `CancellationTokenSource` for this run.
Calling `Create()` again before the previous scope is disposed cancels that previous scope's
token immediately, then starts tracking the new one:

```csharp
private async UniTaskVoid PerformSearchAsync(string query) {
    using var scope = m_SearchHandler.Create(destroyCancellationToken);
    var cancellationToken = scope.Token;
    try {
        await UniTask.Delay(100, cancellationToken: cancellationToken);
        // ...
    } catch (OperationCanceledException) {
        // Search was cancelled, ignore
    }
}
```

This is adapted from `MediaSearchFieldHandler` (`MediaVault.App`): every keystroke that changes
the search text calls `PerformSearchAsync` again, and the `using var scope = m_SearchHandler.Create(...)`
at the top means the previous keystroke's in-flight search is cancelled the instant a new one
starts — there is never more than one search running, and results can't arrive out of order.

`Create` has three overloads:

| Member | Description |
|---|---|
| `Create()` | New scope with its own `CancellationTokenSource`; cancels the previous scope if one is still current |
| `Create(CancellationToken token)` | Same, but `Scope.Token` is linked to `token` as well — cancelling either cancels the scope |
| `Create(CancellationToken token1, CancellationToken token2)` | Same, linked to two external tokens |

The single-token overload is the common case: pass a component's `destroyCancellationToken` (or
a `NavigationContext`'s token) so the scope is also cancelled when the underlying object goes
away, not just when a newer scope supersedes it.

## Scope

`Scope` is what `Create` hands back:

| Member | Description |
|---|---|
| `Token` | The `CancellationToken` to pass into the async work this scope guards |
| `Cancel()` | Cancels this scope's token without waiting for a new scope to replace it |
| `Dispose()` | Releases the scope's `CancellationTokenSource`(s) |

Always pair `Create` with a `using` (or `using var`) so the scope is disposed when the guarded
method returns — on success, on cancellation, or on exception. Disposal has one subtlety worth
knowing: it only clears the handler's tracked `CancellationTokenSource` if this scope is *still*
the current one. If a newer `Create()` call already superseded it, disposing the older scope
after the fact is a no-op on the handler's state (it still releases the scope's own resources).
You never need to reason about this ordering yourself — it just means scopes can be disposed in
any order without one clobbering a newer scope's bookkeeping.

## IsActive and Cancel

`AsyncHandler.IsActive` reports whether a scope is currently current (created and not yet
disposed). `AsyncHandler.Cancel()` cancels that scope's token without creating a replacement —
use it to stop in-flight work on teardown, the way `MediaSearchFieldHandler` cancels the search
handler from `OnDisable`:

```csharp
private void OnDisable() {
    m_SearchField.onValueChanged.RemoveListener(OnSearchTextChanged);
    m_SearchField.onSubmit.RemoveListener(OnSearchFieldSubmit);
    m_SearchHandler.Cancel();
}
```

## The controller-field pattern

The idiom across MediaVault is always the same shape: an `AsyncHandler` as a private field on a
controller, one `Create()` call per re-triggerable operation, and a `Cancel()` call in a teardown
method for good measure. This covers search-as-you-type, navigation-triggered loads, and any other
"the latest request wins" flow without hand-rolled `CancellationTokenSource` bookkeeping at each
call site.

> [!WARNING]
> `AsyncHandler` is not thread-safe. It assumes `Create`, `Cancel`, and `Scope.Dispose` all run on
> the same thread (Unity's main thread, in practice) — there is no locking around the tracked
> `CancellationTokenSource` field.

## See also

- [Delayed and throttled calls](delayed-and-throttled-calls.md) — `DelayedCall` and `ThrottledCall`,
  both built directly on `AsyncHandler`.
