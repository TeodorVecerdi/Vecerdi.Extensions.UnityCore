---
title: Your first service
description: A guided walkthrough building one consumer class that touches results, cancellation, change notification, and a `CanvasGroup` fade together.
order: 2
tags: [getting-started]
sources:
  - Core/Errors/
  - Core/Async/AsyncHandler.cs
  - Core/Notifiable/Notifiable.cs
  - Core/Notifiable/INotifiable.cs
  - Core/Events/PriorityEvent.cs
---

# Your first service

The package's areas are documented one at a time, but real controllers reach across all of them
in the space of a few lines: a service returns a [result](../errors/error-or.md) instead of
throwing, the caller guards the call with an [`AsyncHandler`](../async/async-handler.md) scope so
a re-triggered load cancels the stale one, the loaded value is exposed through a
[`Notifiable<T>`](../events/notifiable.md) so other UI can react without polling, and the panel showing
it all fades in through a `CanvasGroup` and a short UniTask loop. This walkthrough builds one
small, complete example that uses all four so you can see how they fit — not a new API surface,
just the existing ones in their most common shape.

## What we're building

A `FriendPresenceCard`: a `MonoBehaviour` that loads a friend's online/offline status from a
service, shows it once loaded, and fades itself in and out around the load. Showing the card
again — say, because the friend ID changed — cancels whatever load was still in flight. A
separate label component reacts to status changes without the card needing to know it exists.

## Step 1: A result instead of an exception

The service call can fail — no such friend, the backend is unreachable — and that's an expected
outcome, not a bug, so it returns `ErrorOr<T>` rather than throwing:

```csharp
using Cysharp.Threading.Tasks;
using Vecerdi.Extensions.UnityCore.Errors;

public sealed record FriendStatus(string DisplayName, bool IsOnline);

public interface IFriendStatusService {
    UniTask<ErrorOr<FriendStatus>> GetStatusAsync(string friendId, CancellationToken cancellationToken);
}
```

`FriendStatus` is a `record` deliberately: `Notifiable<T>` (step 3) skips raising its change event
when the new value equals the old one, and records get that equality comparison for free. Any
implementation of `GetStatusAsync` returns `Error.NotFound(...)` (or another factory from
[the error model](../errors/error-model.md)) on failure and a `FriendStatus` on success — see
[ErrorOr](../errors/error-or.md) for the full producing/consuming API.

## Step 2: Guarding the load

`FriendPresenceCard` needs an `AsyncHandler` field to own the in-flight load. Every call to load a
status creates a new scope from it; if a load is already running, creating the new scope cancels
the old one immediately:

```csharp
using Vecerdi.Extensions.UnityCore.Async;

public sealed class FriendPresenceCard : MonoBehaviour {
    private readonly AsyncHandler m_LoadHandler = new();
    // ...
}
```

This matters the moment the card can be asked to load a second friend before the first load
finishes — a list scrolling past cards quickly, or a caller re-showing the same card for a
different ID. Without it, an old response could overwrite a newer one. See
[AsyncHandler](../async/async-handler.md) for how `Scope` disposal and the controller-field
pattern work.

## Step 3: Exposing the result

Rather than a plain field, the loaded status lives in a `Notifiable<FriendStatus?>` so other
components can subscribe to changes instead of polling the card every frame. Marking the field
`[Subscribable]` generates a public `ISubscribable<FriendStatus?>`-typed property for it, which
means the containing class must be `partial`:

```csharp
using Vecerdi.Extensions.UnityCore.Events;
using Vecerdi.Extensions.UnityCore.Notifiable;

public sealed partial class FriendPresenceCard : MonoBehaviour {
    [Subscribable] private readonly Notifiable<FriendStatus?> m_Status = new(null);
    // ...
}
```

The generated property is named `StatusChanged` — the field's `m_` prefix stripped, plus
`Changed` appended, because `Notifiable<T>` wraps an event rather than being one itself. The
generator behind `[Subscribable]` ships with the package and applies to any assembly that references
UnityCore; see [the generator](../events/priority-events.md#the-subscribable-generator).
Assigning `m_Status.Value` is enough to notify subscribers — equal values are a no-op, so
re-loading the same status twice in a row doesn't spuriously fire `StatusChanged`.

## Step 4: Showing it

The card holds a serialized `CanvasGroup` and fades it with a plain UniTask loop. It starts
invisible, and the loop runs the alpha up to 1 once the load succeeds:

```csharp
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

[SerializeField] private CanvasGroup m_CanvasGroup = null!;

private async UniTask FadeInAsync(CancellationToken cancellationToken) {
    for (var elapsed = 0f; elapsed < m_FadeDuration; elapsed += Time.deltaTime) {
        SetAlpha(elapsed / m_FadeDuration);
        await UniTask.Yield(cancellationToken);
    }

    SetAlpha(1.0f);
}

// A hidden card must not eat clicks meant for whatever is behind it.
private void SetAlpha(float alpha) {
    m_CanvasGroup.alpha = alpha;
    m_CanvasGroup.blocksRaycasts = alpha > 0.0f;
    m_CanvasGroup.interactable = alpha > 0.0f;
}
```

`SetAlpha` also toggles `blocksRaycasts` and `interactable`, so a card that is fully transparent
stops blocking clicks and starts blocking them again as it fades in. The loop takes the
cancellation token the load already has, so a stale fade stops with the stale load.

## Putting it together

The load method ties the four steps into one flow: create the scope, await the service call,
bail out through `TryGetError` on failure, otherwise update the notifiable and fade in. The
complete listing — including the service interface and the label below — is available as a
compile-verified copyable file at [`assets/FriendPresenceCard.cs`](../assets/FriendPresenceCard.cs).

```csharp
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vecerdi.Extensions.UnityCore;
using Vecerdi.Extensions.UnityCore.Async;
using Vecerdi.Extensions.UnityCore.Errors;
using Vecerdi.Extensions.UnityCore.Events;
using Vecerdi.Extensions.UnityCore.Notifiable;

public sealed partial class FriendPresenceCard : MonoBehaviour {
    [SerializeField] private string m_FriendId = "";
    [SerializeField] private float m_FadeDuration = 0.2f;
    [SerializeField] private CanvasGroup m_CanvasGroup = null!;

    [Subscribable] private readonly Notifiable<FriendStatus?> m_Status = new(null);
    private readonly AsyncHandler m_LoadHandler = new();

    // Set by whatever wires up the scene; a real project would resolve this
    // through its own DI container instead of a bare field.
    public IFriendStatusService FriendStatusService { get; set; } = null!;

    private void Awake() {
        SetAlpha(0.0f);
    }

    private void OnEnable() {
        LoadAsync(m_FriendId, destroyCancellationToken).Forget();
    }

    private void OnDisable() {
        m_LoadHandler.Cancel();
    }

    public void ShowFriend(string friendId) {
        m_FriendId = friendId;
        LoadAsync(friendId, destroyCancellationToken).Forget();
    }

    private async UniTaskVoid LoadAsync(string friendId, CancellationToken cancellationToken) {
        using var scope = m_LoadHandler.Create(cancellationToken);

        var result = await FriendStatusService.GetStatusAsync(friendId, scope.Token);
        if (result.TryGetError(out var error)) {
            Debug.LogWarning($"Failed to load presence for '{friendId}': {error.Description}");
            m_Status.Value = null;
            return;
        }

        m_Status.Value = result.Value;
        await FadeInAsync(scope.Token);
    }

    private async UniTask FadeInAsync(CancellationToken cancellationToken) {
        for (var elapsed = 0f; elapsed < m_FadeDuration; elapsed += Time.deltaTime) {
            SetAlpha(elapsed / m_FadeDuration);
            await UniTask.Yield(cancellationToken);
        }

        SetAlpha(1.0f);
    }

    // A hidden card must not eat clicks meant for whatever is behind it.
    private void SetAlpha(float alpha) {
        m_CanvasGroup.alpha = alpha;
        m_CanvasGroup.blocksRaycasts = alpha > 0.0f;
        m_CanvasGroup.interactable = alpha > 0.0f;
    }
}
```

Calling `ShowFriend` again before a previous load finishes cancels it: `m_LoadHandler.Create`
cancels whatever scope it was still tracking, which cancels `scope.Token`, which cancels the
`await` inside `GetStatusAsync` and the fade loop — the stale call never reaches
`m_Status.Value = result.Value`. `OnDisable` calls `m_LoadHandler.Cancel()` directly so a load
in flight doesn't keep running after the card is disabled.

A second component can react to the card without the card knowing about it, using the generated
`StatusChanged` property the same way you'd use any `ISubscribable<T>`:

```csharp
using TMPro;
using UnityEngine;

public sealed class FriendPresenceLabel : MonoBehaviour {
    [SerializeField] private FriendPresenceCard m_Card = null!;
    [SerializeField] private TMP_Text m_Label = null!;

    private void OnEnable() {
        m_Card.StatusChanged += OnStatusChanged;
    }

    private void OnDisable() {
        m_Card.StatusChanged -= OnStatusChanged;
    }

    private void OnStatusChanged(FriendStatus? status) {
        m_Label.text = status switch {
            null => "…",
            { IsOnline: true } => $"{status.DisplayName} • Online",
            _ => $"{status.DisplayName} • Offline",
        };
    }
}
```

## See also

- [ErrorOr](../errors/error-or.md) — the result type `GetStatusAsync` returns, and the error model
  behind it.
- [AsyncHandler](../async/async-handler.md) — the latest-wins cancellation scope guarding the load.
- [Notifiable](../events/notifiable.md) and [priority events](../events/priority-events.md) — the
  change-notification layer and the `[Subscribable]` generator.
- [Player stats HUD](../tutorials/player-stats-hud.md) — the same `Notifiable` + `[Subscribable]`
  publisher/subscriber shape scaled up to one model and several independent widgets.
