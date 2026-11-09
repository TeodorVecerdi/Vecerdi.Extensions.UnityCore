// Companion file for Documentation~/getting-started/first-service.md.
// The complete "first service" walkthrough result: a result-returning service,
// a latest-wins load guard, [Subscribable] change notification, and a CanvasGroup fade-in.
// Copy into your project and adjust names; files under Documentation~ are not
// compiled by Unity. Requires the Vecerdi.Extensions.UnityCore.Analyzers
// source generator for the [Subscribable] attribute.

using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using Vecerdi.Extensions.UnityCore;
using Vecerdi.Extensions.UnityCore.Async;
using Vecerdi.Extensions.UnityCore.Errors;
using Vecerdi.Extensions.UnityCore.Events;
using Vecerdi.Extensions.UnityCore.Notifiable;

namespace MyApp.Presence;

public sealed record FriendStatus(string DisplayName, bool IsOnline);

public interface IFriendStatusService {
    UniTask<ErrorOr<FriendStatus>> GetStatusAsync(string friendId, CancellationToken cancellationToken);
}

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
