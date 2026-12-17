---
title: AsyncHandler
description: AsyncHandler, which cancels the previous run of an async operation when the operation is started again.
order: 1
tags: [async, cancellation]
sources:
  - Vecerdi.Extensions.Core/Async/AsyncHandler.cs
---

# AsyncHandler

An `AsyncHandler` gives each run of an async operation its own `CancellationToken`, and cancels
the token of the previous run when a new run starts. Use it for an operation that can be
triggered again before it has finished, such as a search that runs on every keystroke, when only
the latest run should complete.

It is in the `Vecerdi.Extensions.UnityCore.Async` namespace, in the `Vecerdi.Extensions.Core`
assembly.

```csharp
using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vecerdi.Extensions.UnityCore.Async;

public sealed class SearchBox : MonoBehaviour {
    private readonly AsyncHandler m_SearchHandler = new();

    public void OnQueryChanged(string query) {
        SearchAsync(query, destroyCancellationToken).Forget();
    }

    private void OnDisable() {
        m_SearchHandler.Cancel();
    }

    private async UniTaskVoid SearchAsync(string query, CancellationToken cancellationToken) {
        using var scope = m_SearchHandler.Create(cancellationToken);
        try {
            var results = await FindItemsAsync(query, scope.Token);
            ShowResults(results);
        } catch (OperationCanceledException) {
            // A newer search started, or the component was disabled or destroyed.
        }
    }

    private UniTask<string[]> FindItemsAsync(string query, CancellationToken cancellationToken) { /* ... */ }
    private void ShowResults(string[] results) { /* ... */ }
}
```

Each call to `SearchAsync` creates a scope. Creating it cancels the scope of the previous call if
that call is still running, so the previous `FindItemsAsync` is cancelled and its results are
never shown.

Keep one handler per operation, in a field. Two operations that share a handler cancel each
other.

## Creating a scope

`Create` returns an `AsyncHandler.Scope`. The scope holds the token for one run.

| Member | Description |
|---|---|
| `Create()` | Cancels the current scope, if there is one, and returns a new scope |
| `Create(CancellationToken token)` | The same. The new scope's token is also cancelled when `token` is cancelled |
| `Create(CancellationToken token1, CancellationToken token2)` | The same, with two outside tokens |

Pass the token your method received to `Create`, as the example does. The work then stops both
when a newer run starts and when the caller cancels. Inside the method, pass `scope.Token` to
everything you await.

`Create` cancels the previous token and returns at once. It does not wait for the previous run to
finish. The previous run ends when the code it is awaiting observes the cancellation.

## Scope members

| Member | Description |
|---|---|
| `Token` | The token to pass to the work of this run |
| `Cancel()` | Cancels this scope's token |
| `Dispose()` | Releases the scope's token sources. If this scope is the handler's current scope, the handler has no current scope afterwards |

Dispose every scope, most easily with `using var`. A scope that is never disposed stays the
handler's current scope, and `IsActive` stays `true`, until a newer scope replaces it or the
handler is cancelled.

Scopes can be disposed in any order. Disposing a scope that a newer scope has replaced releases
its own resources and leaves the newer scope in place.

> [!WARNING]
> Do not use a scope after it is disposed. `Token` and `Cancel()` throw
> `ObjectDisposedException`. If the token has to outlive the method, copy `scope.Token` to a
> local before the scope is disposed.

## Handler members

| Member | Description |
|---|---|
| `IsActive` | `true` while the handler has a current scope: from `Create` until that scope is disposed or the handler is cancelled |
| `Cancel()` | Cancels the current scope's token, after which the handler has no current scope. Does nothing if there is none |

`Cancel` is for code that has the handler but not the scope. `IsActive` is `false` as soon as it
returns. The cancelled run still owns its scope: it sees the cancelled token, and disposes the
scope as usual. Call `Cancel` when the work should stop and no new run will start, for example in
`OnDisable`.

## Threads

`AsyncHandler` is not thread-safe. Call `Create`, `Cancel` and `Scope.Dispose` for one handler
from the same thread, which in Unity is normally the main thread.

## See also

- [Delayed and throttled calls](delayed-and-throttled-calls.md): `DelayedCall` and
  `ThrottledCall`, for running an action after a delay or at most once per interval.
- [Async LINQ helpers](async-linq.md): LINQ-style methods for sequences returned by a `UniTask`.
- [Debounced search](../tutorials/debounced-search.md): a tutorial that cancels the previous
  query of a search field with a scope.
