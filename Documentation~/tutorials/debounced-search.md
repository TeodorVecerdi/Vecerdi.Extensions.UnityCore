---
title: Debounced search
description: Build a search-as-you-type controller that debounces keystrokes, guards the query with latest-wins cancellation, and shapes the result through ErrorOr and awaited LINQ.
order: 1
tags: [tutorials, async]
sources:
  - Async/DelayedCall.cs
  - Async/AsyncHandler.cs
  - Errors/
  - Extensions/EnumerableAsyncExtensions.cs
---

# Debounced search

A search field wired straight to a query wastes work and risks showing stale results: type "b",
"ba", "bat" fast enough and the "b" query can still be running when "bat" fires, with no
guarantee which response lands last. This tutorial builds a `SearchPanelController` that fixes
both problems with three pieces of the package: [`DelayedCall`](../async/delayed-and-throttled-calls.md)
debounces the keystrokes so only the settled query runs, [`AsyncHandler`](../async/async-handler.md)
cancels a stale query the instant a newer one starts, and the search service itself returns an
[`ErrorOr<T>`](../errors/error-or.md) so a failed lookup is just another value to check instead
of an exception to catch. [Awaited LINQ](../async/async-linq.md) shapes the results without an
intermediate local.

## 1. Define the search contract

Before wiring any UI, decide what the controller is calling. The service returns
`UniTask<ErrorOr<IReadOnlyList<SearchHit>>>` — the shape used throughout MediaVault's service
layer for "this can fail for an expected reason, and here's the collection when it doesn't":

```csharp
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Vecerdi.Extensions.UnityCore.Errors;

namespace Game.Search;

public enum SearchHitType {
    Title,
    Genre,
}

public sealed record SearchHit(string Title, SearchHitType Type, double Score);

public interface ISearchService {
    UniTask<ErrorOr<IReadOnlyList<SearchHit>>> SearchAsync(string query, CancellationToken cancellationToken);
}
```

A real implementation might return `Error.Timeout` when a remote lookup takes too long, or
`Error.Unexpected` wrapping whatever exception a database call threw — see [ErrorOr](../errors/error-or.md)
for the full set of factories. The controller doesn't need to know which one it got to do the
right thing; it only needs `TryGetError`.

## 2. Debounce keystrokes with DelayedCall

Wire the controller to an input field's change event, but don't search on every character. A
`DelayedCall` field, constructed once, reschedules its pending action on every call to
`Reschedule` — call it on every keystroke and the search only runs once the user stops typing
for the delay's duration:

```csharp
using System;
using UnityEngine;
using UnityEngine.UI;
using Vecerdi.Extensions.UnityCore.Async;

namespace Game.Search;

public sealed class SearchPanelController : MonoBehaviour {
    [SerializeField] private InputField m_SearchField = null!;
    [SerializeField] private int m_MinimumQueryLength = 2;

    private readonly DelayedCall m_DebounceCall = new();

    private ISearchService m_SearchService = null!;

    public void Initialize(ISearchService searchService) {
        m_SearchService = searchService;
    }

    private void OnEnable() {
        m_SearchField.onValueChanged.AddListener(OnQueryChanged);
    }

    private void OnDisable() {
        m_SearchField.onValueChanged.RemoveListener(OnQueryChanged);
        m_DebounceCall.Cancel();
    }

    private void OnQueryChanged(string text) {
        text = text.Trim();
        if (text.Length < m_MinimumQueryLength) {
            m_DebounceCall.Cancel();
            return;
        }

        m_DebounceCall.Reschedule(TimeSpan.FromMilliseconds(250), () => { /* runs the search — next step */ });
    }
}
```

> [!WARNING]
> `m_DebounceCall` has to be constructed with `= new()` at the field, not left as a bare
> `DelayedCall` default. `DelayedCall` wraps an `AsyncHandler` it allocates in its own field
> initializer, so a default-valued instance has no handler to schedule against — see
> [Delayed and throttled calls](../async/delayed-and-throttled-calls.md) for the full
> explanation.

Below the minimum length, `Cancel()` drops a pending debounce without scheduling a search —
deleting back down to one character shouldn't fire a stale query a quarter-second later.

## 3. Guard the query with AsyncHandler

The delay only debounces the *trigger*. The query itself is still `async`, and the field can
still fire a new query before the previous one's `UniTask` completes — a slow "batman" lookup
racing a fast "bat" one could overwrite the right answer with the wrong one. An `AsyncHandler`
field closes that gap: `Create` hands back a `Scope` whose token is cancelled the moment the
next `Create` call runs, so there is never more than one query in flight.

```csharp
using Cysharp.Threading.Tasks;

private readonly AsyncHandler m_QueryHandler = new();

private void OnQueryChanged(string text) {
    text = text.Trim();
    if (text.Length < m_MinimumQueryLength) {
        m_DebounceCall.Cancel();
        m_QueryHandler.Cancel();
        return;
    }

    m_DebounceCall.Reschedule(TimeSpan.FromMilliseconds(250), () => RunSearchAsync(text).Forget());
}

private async UniTaskVoid RunSearchAsync(string query) {
    using var scope = m_QueryHandler.Create(destroyCancellationToken);
    var cancellationToken = scope.Token;

    // querying and result handling land here in the next two steps
}
```

Passing `destroyCancellationToken` links the scope to the component's own lifetime as well as
to the latest-wins cancellation `Create` already provides — a query still in flight when the
panel is destroyed is cancelled instead of writing results into a dead component. This is the
same shape MediaVault's `MediaSearchFieldHandler` uses for its own search field; see
[AsyncHandler](../async/async-handler.md) for the full `Create`/`Scope` contract. Add
`m_QueryHandler.Cancel()` to `OnDisable` too, so a query started just before the panel is
disabled doesn't keep running:

```csharp
private void OnDisable() {
    m_SearchField.onValueChanged.RemoveListener(OnQueryChanged);
    m_DebounceCall.Cancel();
    m_QueryHandler.Cancel();
}
```

## 4. Consume the result with TryGetError

Now the actual call. `SearchAsync` returns an `ErrorOr<IReadOnlyList<SearchHit>>`; the standard
way to unwrap it is `TryGetError` with an early return, which keeps the happy path unindented:

```csharp
using System;
using System.Collections.Generic;

public event Action<IReadOnlyList<SearchHit>>? ResultsUpdated;
public event Action? SearchFailed;

private async UniTaskVoid RunSearchAsync(string query) {
    using var scope = m_QueryHandler.Create(destroyCancellationToken);
    var cancellationToken = scope.Token;

    var searchResult = await m_SearchService.SearchAsync(query, cancellationToken);
    if (searchResult.TryGetError(out var error)) {
        Debug.LogWarning($"Search failed for '{query}': {error.Description}");
        SearchFailed?.Invoke();
        return;
    }

    ResultsUpdated?.Invoke(searchResult.Value);
}
```

This already works, but it hands `searchResult.Value` to the UI exactly as the service returned
it. The next step reshapes it — filtering out excluded categories and ranking the rest — without
an intermediate local for the awaited value.

## 5. Shape the matches with awaited LINQ

Filtering and sorting a collection you just awaited normally needs a local: await, then `Where`,
then `OrderByDescending`, then `ToList`. `EnumerableAsyncExtensions` lifts those operators onto
the task itself, so the pipeline reads as one expression. Split the `ErrorOr` handling into its
own method that returns `UniTask<IEnumerable<SearchHit>>` — an empty sequence on failure — and
the LINQ chain becomes the caller:

```csharp
using System.Collections.Generic;
using Vecerdi.Extensions.UnityCore.Extensions;

private readonly HashSet<SearchHitType> m_ExcludedTypes = [];

private async UniTaskVoid RunSearchAsync(string query) {
    using var scope = m_QueryHandler.Create(destroyCancellationToken);
    var cancellationToken = scope.Token;

    var hits = await GetMatchingHitsAsync(query, cancellationToken)
        .WhereAsync(hit => !m_ExcludedTypes.Contains(hit.Type))
        .OrderByDescendingAsync(hit => hit.Score)
        .ToList();

    ResultsUpdated?.Invoke(hits);
}

private async UniTask<IEnumerable<SearchHit>> GetMatchingHitsAsync(string query, CancellationToken cancellationToken) {
    var searchResult = await m_SearchService.SearchAsync(query, cancellationToken);
    if (searchResult.TryGetError(out var error)) {
        Debug.LogWarning($"Search failed for '{query}': {error.Description}");
        SearchFailed?.Invoke();
        return [];
    }

    return searchResult.Value;
}
```

`WhereAsync` and `OrderByDescendingAsync` both await their source once and apply the ordinary
LINQ operator to the result — no additional scheduling, no additional cancellation. `ToList`
has an overload that accepts the `IOrderedEnumerable<T>` the descending sort produces, so the
whole chain type-checks without an intermediate cast; [Awaited LINQ](../async/async-linq.md)
covers the rest of the operator set, including a concurrent `SelectAsync` overload this pipeline
doesn't need.

Excluding a category is now a one-line `HashSet<SearchHitType>` toggle from outside the
controller — a caller that only wants title matches, for instance, adds `SearchHitType.Genre`
to `m_ExcludedTypes` and the filter takes effect on the next keystroke.

## 6. The complete controller

```csharp
using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using Vecerdi.Extensions.UnityCore.Async;
using Vecerdi.Extensions.UnityCore.Errors;
using Vecerdi.Extensions.UnityCore.Extensions;

namespace Game.Search;

public enum SearchHitType {
    Title,
    Genre,
}

public sealed record SearchHit(string Title, SearchHitType Type, double Score);

public interface ISearchService {
    UniTask<ErrorOr<IReadOnlyList<SearchHit>>> SearchAsync(string query, CancellationToken cancellationToken);
}

public sealed class SearchPanelController : MonoBehaviour {
    [SerializeField] private InputField m_SearchField = null!;
    [SerializeField] private int m_MinimumQueryLength = 2;

    private readonly DelayedCall m_DebounceCall = new();
    private readonly AsyncHandler m_QueryHandler = new();
    private readonly HashSet<SearchHitType> m_ExcludedTypes = [];

    private ISearchService m_SearchService = null!;

    public event Action<IReadOnlyList<SearchHit>>? ResultsUpdated;
    public event Action? SearchFailed;

    public void Initialize(ISearchService searchService) {
        m_SearchService = searchService;
    }

    private void OnEnable() {
        m_SearchField.onValueChanged.AddListener(OnQueryChanged);
    }

    private void OnDisable() {
        m_SearchField.onValueChanged.RemoveListener(OnQueryChanged);
        m_DebounceCall.Cancel();
        m_QueryHandler.Cancel();
    }

    private void OnQueryChanged(string text) {
        text = text.Trim();
        if (text.Length < m_MinimumQueryLength) {
            m_DebounceCall.Cancel();
            m_QueryHandler.Cancel();
            return;
        }

        m_DebounceCall.Reschedule(TimeSpan.FromMilliseconds(250), () => RunSearchAsync(text).Forget());
    }

    private async UniTaskVoid RunSearchAsync(string query) {
        using var scope = m_QueryHandler.Create(destroyCancellationToken);
        var cancellationToken = scope.Token;

        var hits = await GetMatchingHitsAsync(query, cancellationToken)
            .WhereAsync(hit => !m_ExcludedTypes.Contains(hit.Type))
            .OrderByDescendingAsync(hit => hit.Score)
            .ToList();

        ResultsUpdated?.Invoke(hits);
    }

    private async UniTask<IEnumerable<SearchHit>> GetMatchingHitsAsync(string query, CancellationToken cancellationToken) {
        var searchResult = await m_SearchService.SearchAsync(query, cancellationToken);
        if (searchResult.TryGetError(out var error)) {
            Debug.LogWarning($"Search failed for '{query}': {error.Description}");
            SearchFailed?.Invoke();
            return [];
        }

        return searchResult.Value;
    }
}
```

## Where to go next

- [AsyncHandler](../async/async-handler.md) — the cancellation manager behind the query scope,
  including why `Scope` disposal order never corrupts the handler's state.
- [Delayed and throttled calls](../async/delayed-and-throttled-calls.md) — `DelayedCall`'s
  sibling `ThrottledCall`, for rate-limiting instead of debouncing.
- [ErrorOr](../errors/error-or.md) — the rest of the result type's surface, including `Map` for
  chaining transforms without an early return.
- [Awaited LINQ](../async/async-linq.md) — the full operator table, including the concurrent
  `SelectAsync` overload.
- [Artwork cache](artwork-cache.md) — the next tutorial, for loading a poster per search result
  card.
