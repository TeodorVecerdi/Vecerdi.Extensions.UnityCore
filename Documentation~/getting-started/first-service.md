---
title: Your first service
description: A walkthrough that builds one component using results, a cancellation scope and a notifiable value together.
order: 2
tags: [getting-started]
sources:
  - Vecerdi.Extensions.Core/Errors/
  - Vecerdi.Extensions.Core/Async/AsyncHandler.cs
  - Vecerdi.Extensions.Core/Notifiable/Notifiable.cs
  - Vecerdi.Extensions.Core/SubscribableAttribute.cs
  - Documentation~/assets/FriendPresenceCard.cs
---

# Your first service

This walkthrough builds one small component that uses three parts of the package together:

- a [result](../errors/error-or.md), for a service call that can fail,
- an [`AsyncHandler`](../async/async-handler.md), to cancel a load when a newer one starts,
- a [`Notifiable<T>`](../events/notifiable.md), so other components can follow the loaded value.

The component is a `FriendPresenceCard`. It loads a friend's online status from a service, stores
it, and fades itself in. Asking it to show another friend cancels a load that is still running. A
separate label component follows the status without the card knowing about it.

The complete code is in [`assets/FriendPresenceCard.cs`](../assets/FriendPresenceCard.cs).

## Step 1: Return a result

Loading the status can fail: the friend may not exist, or the server may be unreachable. The
service returns an `ErrorOr<FriendStatus>`, which holds either the status or an error:

```csharp
using System.Threading;
using Cysharp.Threading.Tasks;
using Vecerdi.Extensions.UnityCore.Errors;

public sealed record FriendStatus(string DisplayName, bool IsOnline);

public interface IFriendStatusService {
    UniTask<ErrorOr<FriendStatus>> GetStatusAsync(string friendId, CancellationToken cancellationToken);
}
```

An implementation returns a `FriendStatus` on success and an error such as
`Error.NotFound("No such friend.")` on failure. Both convert to `ErrorOr<FriendStatus>`
implicitly.

`FriendStatus` is a record so that two statuses with the same contents compare equal. Step 3
relies on that.

## Step 2: Cancel the previous load

The card keeps an `AsyncHandler`. Each load creates a scope from it, and creating a scope cancels
the one before it:

```csharp
using Vecerdi.Extensions.UnityCore.Async;

private readonly AsyncHandler m_LoadHandler = new();

private async UniTaskVoid LoadAsync(string friendId, CancellationToken cancellationToken) {
    using var scope = m_LoadHandler.Create(cancellationToken);

    var result = await FriendStatusService.GetStatusAsync(friendId, scope.Token);
    // ...
}
```

`scope.Token` is cancelled when a newer scope is created, when `m_LoadHandler.Cancel()` is
called, or when the token passed to `Create` is cancelled. If the card is asked for a second
friend while the first load is running, the first load stops and cannot overwrite the newer
result.

## Step 3: Store the value in a notifiable

The loaded status goes into a `Notifiable<FriendStatus?>`, which raises an event when its value
changes. `[Subscribable]` generates a public property for that event, so the class has to be
`partial`:

```csharp
using Vecerdi.Extensions.UnityCore;
using Vecerdi.Extensions.UnityCore.Notifiable;

public sealed partial class FriendPresenceCard : MonoBehaviour {
    [Subscribable] private readonly Notifiable<FriendStatus?> m_Status = new(null);
}
```

The generated property is called `StatusChanged`. Setting `m_Status.Value` calls its handlers,
unless the new value equals the current one. Loading the same status twice therefore raises the
event once.

## Step 4: Put it together

`LoadAsync` creates the scope, calls the service, and checks the result with `TryGetError`. On
failure it logs the error and clears the status. On success it stores the status and fades the
card in.

```csharp
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vecerdi.Extensions.UnityCore;
using Vecerdi.Extensions.UnityCore.Async;
using Vecerdi.Extensions.UnityCore.Errors;
using Vecerdi.Extensions.UnityCore.Notifiable;

public sealed partial class FriendPresenceCard : MonoBehaviour {
    [SerializeField] private string m_FriendId = "";
    [SerializeField] private float m_FadeDuration = 0.2f;
    [SerializeField] private CanvasGroup m_CanvasGroup = null!;

    [Subscribable] private readonly Notifiable<FriendStatus?> m_Status = new(null);
    private readonly AsyncHandler m_LoadHandler = new();

    // Assigned by whatever sets up the scene.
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
        for (var elapsed = 0.0f; elapsed < m_FadeDuration; elapsed += Time.deltaTime) {
            SetAlpha(elapsed / m_FadeDuration);
            await UniTask.Yield(cancellationToken);
        }

        SetAlpha(1.0f);
    }

    // A hidden card should not block clicks on what is behind it.
    private void SetAlpha(float alpha) {
        m_CanvasGroup.alpha = alpha;
        m_CanvasGroup.blocksRaycasts = alpha > 0.0f;
        m_CanvasGroup.interactable = alpha > 0.0f;
    }
}
```

The fade uses `scope.Token` too, so a fade that belongs to a cancelled load stops with it.
`OnDisable` cancels the handler so that a load does not keep running after the card is disabled.

## Step 5: Follow the value from another component

A label can show the status by subscribing to the generated `StatusChanged` property:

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

- [ErrorOr](../errors/error-or.md): returning and reading results.
- [AsyncHandler](../async/async-handler.md): scopes and how they are cancelled.
- [Notifiable](../events/notifiable.md) and [priority events](../events/priority-events.md):
  values that raise events, and the `[Subscribable]` generator.
- [Tutorials](../tutorials/README.md): longer walkthroughs, starting with a debounced search
  field.
