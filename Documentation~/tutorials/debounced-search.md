---
title: Debounced search
description: Build a search-as-you-type field for a desktop asset browser that debounces keystrokes, guards the query with latest-wins cancellation, and shapes the result through ErrorOr and Map.
order: 1
tags: [tutorials, async]
sources:
  - Async/DelayedCall.cs
  - Async/AsyncHandler.cs
  - Errors/
  - Errors/ErrorOrExtensions.Map.cs
---

# Debounced search

This tutorial builds the search box of a desktop asset-browser tool — the kind of window that
sits over a large local library of textures, audio clips, and prefabs and filters it live as you
type. A field wired straight to a query wastes work and risks showing stale results: type "b",
"ba", "bat" fast enough and the "b" query can still be running when "bat" fires, with no
guarantee which response lands last. The `AssetSearchController` you build here fixes both
problems with three pieces of the package: [`DelayedCall`](../async/delayed-and-throttled-calls.md)
debounces the keystrokes so only the settled query runs, [`AsyncHandler`](../async/async-handler.md)
cancels a stale query the instant a newer one starts, and the search service returns an
[`ErrorOr<T>`](../errors/error-or.md) so a failed lookup is just another value to check instead
of an exception to catch. [`Map`](../errors/error-or.md#composing-results) shapes the successful
result without ever letting a failure reach the results event.

## What you'll build

A single `MonoBehaviour` on the search field that turns a stream of keystrokes into at most one
in-flight query and raises exactly one of two events per settled query — `ResultsUpdated` with a
filtered, ranked list, or `SearchFailed` when the service reports an error. The data flow it
implements:

```
keystroke ─▶ DelayedCall (250 ms) ─▶ AsyncHandler scope ─▶ SearchAsync ──▶ ErrorOr
   (every char)   (only the settled     (cancels the stale      │
                   query survives)       query in flight)        ├─ error ─▶ SearchFailed
                                                                 └─ value ─▶ Map(filter+rank) ─▶ ResultsUpdated
```

<!-- CAPTURE: The asset-browser tool window with the search field focused and a few characters
     typed, the results list below it showing several ranked entries (a texture, an audio clip,
     a prefab) each with a small type icon. Crop to the search field and the top of the results
     list. -->
![The asset browser search field with live results](images/debounced-search-field.png)

## 1. Define the search contract

Before wiring any UI, decide what the controller is calling. The service returns
`UniTask<ErrorOr<IReadOnlyList<SearchHit>>>` — "this can fail for an expected reason, and here's
the collection when it doesn't":

```csharp
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Vecerdi.Extensions.UnityCore.Errors;

namespace Toolkit.AssetBrowser;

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

A real implementation might return `Error.Timeout` when scanning the library takes too long, or
`Error.Unexpected` wrapping whatever exception a file-index read threw — see
[ErrorOr](../errors/error-or.md) for the full set of factories. The controller doesn't need to
know which one it got to do the right thing; it only needs `TryGetError`.

## 2. Debounce keystrokes with DelayedCall

Wire the controller to the input field's change event, but don't search on every character. A
`DelayedCall` field, constructed once, reschedules its pending action on every call to
`Reschedule` — call it on every keystroke and the search only runs once the user stops typing for
the delay's duration:

```csharp
using System;
using UnityEngine;
using UnityEngine.UI;
using Vecerdi.Extensions.UnityCore.Async;

namespace Toolkit.AssetBrowser;

public sealed class AssetSearchController : MonoBehaviour {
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
still fire a new query before the previous one's `UniTask` completes — a slow "background" lookup
racing a fast "back" one could overwrite the right answer with the wrong one. An `AsyncHandler`
field closes that gap: `Create` hands back a `Scope` whose token is cancelled the moment the next
`Create` call runs, so there is never more than one query in flight.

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

Passing `destroyCancellationToken` links the scope to the component's own lifetime as well as to
the latest-wins cancellation `Create` already provides — a query still in flight when the window
is closed is cancelled instead of writing results into a dead component. See
[AsyncHandler](../async/async-handler.md) for the full `Create`/`Scope` contract. Add
`m_QueryHandler.Cancel()` to `OnDisable` too, so a query started just before the panel is disabled
doesn't keep running:

```csharp
private void OnDisable() {
    m_SearchField.onValueChanged.RemoveListener(OnQueryChanged);
    m_DebounceCall.Cancel();
    m_QueryHandler.Cancel();
}
```

## 4. Consume the result with TryGetError

Now the actual call. `SearchAsync` returns an `ErrorOr<IReadOnlyList<SearchHit>>`; the standard
way to unwrap it is `TryGetError` with an early return, which keeps the happy path unindented and
fires exactly one event either way:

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
it. The next step reshapes it — filtering out excluded kinds and ranking the rest — and it does so
*without weakening the guarantee that `ResultsUpdated` only fires on success.*

## 5. Shape the matches with Map

The reshaping is a filter and a sort: drop the asset kinds the user has toggled off, then rank
what's left by score. The tempting move is to await the result, transform the value, and fire the
event — but if you split the transform into a helper that returns a bare list, "no results" and
"the search failed" both collapse into an empty list, and the caller can no longer tell them
apart. That's the trap: firing `ResultsUpdated` with an empty list on a *failure* is wrong, since
`SearchFailed` is supposed to own that case.

Keep the error and the value together through the transform with [`Map`](../errors/error-or.md#composing-results).
`Map` runs its function only on the success branch and passes an error straight through, so the
result you check afterward is still an `ErrorOr` — the filter and sort never touch the failure
path:

```csharp
using System.Collections.Generic;
using System.Linq;
using Vecerdi.Extensions.UnityCore.Errors;

private readonly HashSet<AssetKind> m_ExcludedKinds = [];

private async UniTaskVoid RunSearchAsync(string query) {
    using var scope = m_QueryHandler.Create(destroyCancellationToken);
    var cancellationToken = scope.Token;

    var shapedResult = await m_SearchService.SearchAsync(query, cancellationToken)
        .Map(hits => (IReadOnlyList<SearchHit>)hits
            .Where(hit => !m_ExcludedKinds.Contains(hit.Kind))
            .OrderByDescending(hit => hit.Score)
            .ToList());

    if (shapedResult.TryGetError(out var error)) {
        Debug.LogWarning($"Search failed for '{query}': {error.Description}");
        SearchFailed?.Invoke();
        return;
    }

    ResultsUpdated?.Invoke(shapedResult.Value);
}
```

`Map` here is the `UniTask<ErrorOr<T>>` overload: it awaits the search task, and on success applies
the lambda to produce a new `ErrorOr<IReadOnlyList<SearchHit>>`, on failure returns the same error
untouched. The `TryGetError` check still gates both events, so a failed search fires `SearchFailed`
and *only* `SearchFailed` — the filter-and-rank lambda never ran. Excluding a kind is now a
one-line `HashSet<AssetKind>` toggle from outside the controller: a caller that only wants
textures adds `AssetKind.AudioClip` and `AssetKind.Prefab` to `m_ExcludedKinds`, and the filter
takes effect on the next keystroke.

<!-- CAPTURE: The asset browser with the kind-filter toggles visible (Texture / AudioClip /
     Prefab) with AudioClip and Prefab toggled off, and the results list below showing only
     texture entries, ranked. Crop to the filter row and the results list. -->
![The results list filtered to a single asset kind](images/debounced-search-kind-filter.png)

> [!TIP]
> When there's no error to carry through the transform — a collection you awaited from a source
> that can't fail — reach for [awaited LINQ](../async/async-linq.md) instead: `WhereAsync`,
> `OrderByDescendingAsync`, and `ToList` chain the same operators directly onto the task without
> the `ErrorOr` wrapper. `Map` is the right tool *here* precisely because the failure has to
> survive the shaping.

## 6. The complete controller

```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using Vecerdi.Extensions.UnityCore.Async;
using Vecerdi.Extensions.UnityCore.Errors;

namespace Toolkit.AssetBrowser;

public enum AssetKind {
    Texture,
    AudioClip,
    Prefab,
}

public sealed record SearchHit(string Name, AssetKind Kind, double Score);

public interface ISearchService {
    UniTask<ErrorOr<IReadOnlyList<SearchHit>>> SearchAsync(string query, CancellationToken cancellationToken);
}

public sealed class AssetSearchController : MonoBehaviour {
    [SerializeField] private InputField m_SearchField = null!;
    [SerializeField] private int m_MinimumQueryLength = 2;

    private readonly DelayedCall m_DebounceCall = new();
    private readonly AsyncHandler m_QueryHandler = new();
    private readonly HashSet<AssetKind> m_ExcludedKinds = [];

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

        var shapedResult = await m_SearchService.SearchAsync(query, cancellationToken)
            .Map(hits => (IReadOnlyList<SearchHit>)hits
                .Where(hit => !m_ExcludedKinds.Contains(hit.Kind))
                .OrderByDescending(hit => hit.Score)
                .ToList());

        if (shapedResult.TryGetError(out var error)) {
            Debug.LogWarning($"Search failed for '{query}': {error.Description}");
            SearchFailed?.Invoke();
            return;
        }

        ResultsUpdated?.Invoke(shapedResult.Value);
    }
}
```

## Where to go next

- [AsyncHandler](../async/async-handler.md) — the cancellation manager behind the query scope,
  including why `Scope` disposal order never corrupts the handler's state.
- [Delayed and throttled calls](../async/delayed-and-throttled-calls.md) — `DelayedCall`'s sibling
  `ThrottledCall`, for rate-limiting instead of debouncing. The
  [ability cooldowns](ability-cooldowns.md) tutorial builds on both.
- [ErrorOr](../errors/error-or.md) — the rest of the result type's surface, including the other
  `Map` overloads and `WrapExceptions` for the boundary with exception-throwing code.
- [Awaited LINQ](../async/async-linq.md) — the operator set for shaping a collection you awaited
  from a source that can't fail.
- [Artwork cache](artwork-cache.md) — loading an icon per search result card without leaking it.
