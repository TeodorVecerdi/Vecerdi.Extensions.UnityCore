---
title: Debounced search
description: A search field that waits until typing stops, cancels the query it replaces, and keeps a failed search apart from an empty result.
order: 1
tags: [tutorials, async, errors]
sources:
  - Vecerdi.Extensions.Core/Async/DelayedCall.cs
  - Vecerdi.Extensions.Core/Async/AsyncHandler.cs
  - Vecerdi.Extensions.Core/Errors/Error.cs
  - Vecerdi.Extensions.Core/Errors/ErrorOr.cs
  - Vecerdi.Extensions.UnityCore/Extensions/ErrorOrAsyncExtensions.cs
---

# Debounced search

This tutorial builds a search field that queries as you type. A field that starts a query on
every key press has two problems:

- It does work nobody sees. Typing "bat" starts three queries, and only the last one matters.
- It can show the wrong results. If the query for "b" takes longer than the query for "bat",
  its results arrive last and replace the right ones.

The controller built here solves both with three parts of the package:

- [`DelayedCall`](../async/delayed-and-throttled-calls.md) starts a query only after typing has
  stopped for a moment.
- [`AsyncHandler`](../async/async-handler.md) cancels the query that is running when a new one
  starts.
- [`ErrorOr<T>`](../errors/error-or.md) lets the search service report a failure as a value, so
  the controller can tell a failed search from one that found nothing.

## The search service

The controller needs something to call. This tutorial uses an interface, so the search itself can
be anything: a scan of local files, a database query, a web request.

```csharp
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Vecerdi.Extensions.UnityCore.Errors;

public enum AssetKind {
    Texture,
    AudioClip,
    Prefab,
}

public sealed record SearchHit(string Name, AssetKind Kind, double Score);

public interface ISearchService {
    UniTask<ErrorOr<IReadOnlyList<SearchHit>>> SearchAsync(string query, CancellationToken cancellationToken);
}
```

The method returns an `ErrorOr<IReadOnlyList<SearchHit>>`: the hits, or an `Error` that says why
there are none. An implementation creates the error with one of the factory methods, such as
`Error.Timeout("The index did not answer in time")`.

## Step 1: Wait until typing stops

Keep a `DelayedCall` in a field and call `Reschedule` on every change of the text. Each call
replaces the one before it, so the action runs once, after no change has arrived for the length
of the delay.

```csharp
using System;
using TMPro;
using UnityEngine;
using Vecerdi.Extensions.UnityCore.Async;

public sealed class AssetSearchController : MonoBehaviour {
    [SerializeField] private TMP_InputField m_SearchField = null!;
    [SerializeField] private int m_MinimumQueryLength = 2;

    private readonly DelayedCall m_SearchCall = new();
    private ISearchService m_SearchService = null!;

    public void Initialize(ISearchService searchService) {
        m_SearchService = searchService;
    }

    private void OnEnable() {
        m_SearchField.onValueChanged.AddListener(OnQueryChanged);
    }

    private void OnDisable() {
        m_SearchField.onValueChanged.RemoveListener(OnQueryChanged);
        m_SearchCall.Cancel();
    }

    private void OnQueryChanged(string text) {
        var query = text.Trim();
        if (query.Length < m_MinimumQueryLength) {
            m_SearchCall.Cancel();
            return;
        }

        m_SearchCall.Reschedule(TimeSpan.FromMilliseconds(250), () => Debug.Log($"Search for {query}"));
    }
}
```

`Cancel` drops the pending call. The controller calls it in two places:

- When the text gets shorter than the minimum. Otherwise deleting down to one character would
  still run the search that was scheduled for two.
- In `OnDisable`, so that a disabled field does not search a quarter of a second later.

## Step 2: Cancel the previous query

The delay limits how often a query starts. It does not stop two queries from running at the same
time: a slow one can still be running when the next one starts.

An `AsyncHandler` takes care of that. Each call to `Create` returns a scope with a cancellation
token, and cancels the token of the scope created before it. Pass the token to the search, and
starting a new query cancels the old one.

```csharp
using Cysharp.Threading.Tasks;

private readonly AsyncHandler m_QueryHandler = new();

private void OnQueryChanged(string text) {
    var query = text.Trim();
    if (query.Length < m_MinimumQueryLength) {
        m_SearchCall.Cancel();
        m_QueryHandler.Cancel(); // New: also stop the query that is running.
        return;
    }

    // Changed: the delayed action now starts the search.
    m_SearchCall.Reschedule(TimeSpan.FromMilliseconds(250), () => SearchAsync(query).Forget());
}

private async UniTaskVoid SearchAsync(string query) {
    // Creating a scope cancels the token of the scope before it.
    using var scope = m_QueryHandler.Create(destroyCancellationToken);
    var result = await m_SearchService.SearchAsync(query, scope.Token);

    // Step 3 reads the result here.
}
```

`Create` takes a token of your own as well. With `destroyCancellationToken`, the scope's token is
also cancelled when the component is destroyed.

`m_QueryHandler.Cancel()` cancels the running query without starting another. Call it wherever
the pending call is cancelled: above, and in `OnDisable`.

```csharp
private void OnDisable() {
    m_SearchField.onValueChanged.RemoveListener(OnQueryChanged);
    m_SearchCall.Cancel();
    m_QueryHandler.Cancel();
}
```

## Step 3: Read the result

A cancelled query still comes back. Depending on the service, it returns an error, returns the
hits it already had, or throws `OperationCanceledException`. None of these should reach the
screen, because a newer query is on its way. So check the token first:

```csharp
using System.Collections.Generic;

public event Action<IReadOnlyList<SearchHit>>? ResultsUpdated;
public event Action<Error>? SearchFailed;

private async UniTaskVoid SearchAsync(string query) {
    using var scope = m_QueryHandler.Create(destroyCancellationToken);
    var result = await m_SearchService.SearchAsync(query, scope.Token);

    // New: a newer query replaced this one, so its result is dropped.
    if (scope.Token.IsCancellationRequested) {
        return;
    }

    // New: one event per query, for the error or for the hits.
    if (result.TryGetError(out var error)) {
        SearchFailed?.Invoke(error);
        return;
    }

    ResultsUpdated?.Invoke(result.Value);
}
```

`TryGetError` returns `true` and the error when the search failed. After the check, `Value` is
safe to read. The controller raises one event for each query that was not replaced:
`SearchFailed` with the error, or `ResultsUpdated` with the hits. A search that finds nothing
raises `ResultsUpdated` with an empty list.

An `OperationCanceledException` thrown by the service ends the method at the `await`. UniTask
does not report that exception for a `UniTaskVoid` method, so nothing is logged.

## Step 4: Filter and sort the hits

The results list should leave out the kinds the user has switched off and show the best matches
first. The filter and the sort only apply to hits, so they must not run when the search failed,
and the error has to stay intact.

`Map` does that. It converts the value of a result and passes an error through without calling
the function. The version used here is for a `UniTask<ErrorOr<T>>`: it awaits the task first. It
is in the `Vecerdi.Extensions.UnityCore.Extensions` namespace, which needs its own `using` line.

```csharp
using System.Linq;
using Vecerdi.Extensions.UnityCore.Extensions;

private readonly HashSet<AssetKind> m_ExcludedKinds = new();

public void SetKindExcluded(AssetKind kind, bool excluded) {
    if (excluded) {
        m_ExcludedKinds.Add(kind);
    } else {
        m_ExcludedKinds.Remove(kind);
    }
}

private async UniTaskVoid SearchAsync(string query) {
    using var scope = m_QueryHandler.Create(destroyCancellationToken);

    // Changed: the hits go through Shape. An error skips it.
    var result = await m_SearchService.SearchAsync(query, scope.Token).Map(Shape);
    if (scope.Token.IsCancellationRequested) {
        return;
    }

    if (result.TryGetError(out var error)) {
        SearchFailed?.Invoke(error);
        return;
    }

    ResultsUpdated?.Invoke(result.Value);
}

// New: what Map applies to the hits of a successful search.
private IReadOnlyList<SearchHit> Shape(IReadOnlyList<SearchHit> hits) {
    return hits
        .Where(hit => !m_ExcludedKinds.Contains(hit.Kind))
        .OrderByDescending(hit => hit.Score)
        .ToList();
}
```

The rest of the method is unchanged. `result` is still an `ErrorOr<IReadOnlyList<SearchHit>>`,
and a failed search still raises `SearchFailed` alone.

A change made with `SetKindExcluded` applies from the next search. To apply it at once, run the
search again for the current text.

## The complete controller

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using Vecerdi.Extensions.UnityCore.Async;
using Vecerdi.Extensions.UnityCore.Errors;
using Vecerdi.Extensions.UnityCore.Extensions;

public sealed class AssetSearchController : MonoBehaviour {
    [SerializeField] private TMP_InputField m_SearchField = null!;
    [SerializeField] private int m_MinimumQueryLength = 2;

    private readonly DelayedCall m_SearchCall = new();
    private readonly AsyncHandler m_QueryHandler = new();
    private readonly HashSet<AssetKind> m_ExcludedKinds = new();
    private ISearchService m_SearchService = null!;

    public event Action<IReadOnlyList<SearchHit>>? ResultsUpdated;
    public event Action<Error>? SearchFailed;

    public void Initialize(ISearchService searchService) {
        m_SearchService = searchService;
    }

    public void SetKindExcluded(AssetKind kind, bool excluded) {
        if (excluded) {
            m_ExcludedKinds.Add(kind);
        } else {
            m_ExcludedKinds.Remove(kind);
        }
    }

    private void OnEnable() {
        m_SearchField.onValueChanged.AddListener(OnQueryChanged);
    }

    private void OnDisable() {
        m_SearchField.onValueChanged.RemoveListener(OnQueryChanged);
        m_SearchCall.Cancel();
        m_QueryHandler.Cancel();
    }

    private void OnQueryChanged(string text) {
        var query = text.Trim();
        if (query.Length < m_MinimumQueryLength) {
            m_SearchCall.Cancel();
            m_QueryHandler.Cancel();
            return;
        }

        m_SearchCall.Reschedule(TimeSpan.FromMilliseconds(250), () => SearchAsync(query).Forget());
    }

    private async UniTaskVoid SearchAsync(string query) {
        using var scope = m_QueryHandler.Create(destroyCancellationToken);
        var result = await m_SearchService.SearchAsync(query, scope.Token).Map(Shape);
        if (scope.Token.IsCancellationRequested) {
            return;
        }

        if (result.TryGetError(out var error)) {
            SearchFailed?.Invoke(error);
            return;
        }

        ResultsUpdated?.Invoke(result.Value);
    }

    private IReadOnlyList<SearchHit> Shape(IReadOnlyList<SearchHit> hits) {
        return hits
            .Where(hit => !m_ExcludedKinds.Contains(hit.Kind))
            .OrderByDescending(hit => hit.Score)
            .ToList();
    }
}
```

## See also

- [Delayed and throttled calls](../async/delayed-and-throttled-calls.md): `DelayedCall` in full,
  and `ThrottledCall` for limiting a rate instead of waiting for a pause.
- [AsyncHandler](../async/async-handler.md): scopes, their tokens, and cancelling from outside.
- [ErrorOr](../errors/error-or.md): returning and reading results, and the other
  [extension methods](../errors/error-or.md#extensions) beside `Map`.
