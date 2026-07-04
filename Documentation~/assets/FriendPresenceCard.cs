// Companion file for Documentation~/getting-started/first-service.md.
// The complete "first service" walkthrough result: a result-returning service,
// a latest-wins load guard, [Subscribable] change notification, and fade-in.
// Copy into your project and adjust names; files under Documentation~ are not
// compiled by Unity. Requires the Vecerdi.Extensions.UnityCore.Analyzers
// source generator for the [Subscribable] attribute.

using System.Threading;
using Cysharp.Threading.Tasks;
using LitMotion;
using TMPro;
using UnityEngine;
using Vecerdi.Extensions.UnityCore;
using Vecerdi.Extensions.UnityCore.Async;
using Vecerdi.Extensions.UnityCore.Errors;
using Vecerdi.Extensions.UnityCore.Events;
using Vecerdi.Extensions.UnityCore.Notifiable;
using Vecerdi.Extensions.UnityCore.UI.Interfaces;

namespace MyApp.Presence;

public sealed record FriendStatus(string DisplayName, bool IsOnline);

public interface IFriendStatusService {
    UniTask<ErrorOr<FriendStatus>> GetStatusAsync(string friendId, CancellationToken cancellationToken);
}

public sealed partial class FriendPresenceCard : BaseUIBehaviour {
    [SerializeField] private string m_FriendId = "";
    [SerializeField] private float m_FadeDuration = 0.2f;

    [Subscribable] private readonly Notifiable<FriendStatus?> m_Status = new(null);
    private readonly AsyncHandler m_LoadHandler = new();

    private IFadeable Fadeable => field ??= AsFadeable(manageRaycasting: true);

    // Set by whatever wires up the scene; a real project would resolve this
    // through its own DI container instead of a bare field.
    public IFriendStatusService FriendStatusService { get; set; } = null!;

    private void Awake() {
        Fadeable.Alpha = 0.0f;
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
        await Fadeable.AnimateAlpha(1.0f, m_FadeDuration).ToUniTask(scope.Token);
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
