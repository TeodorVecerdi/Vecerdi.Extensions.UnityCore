// Companion file for the "Ability cooldowns" tutorial:
// Documentation~/tutorials/ability-cooldowns.md
//
// An ability-bar slot: DelayedCall owns the authoritative "ready again" flip, ThrottledCall
// rate-limits the blocked-cast feedback, and Update drives the radial cooldown overlay from the
// remaining time. Requires UniTask (via the package's Async structs).

using System;
using UnityEngine;
using UnityEngine.UI;
using Vecerdi.Extensions.UnityCore.Async;

namespace Game.Abilities;

public sealed class AbilitySlot : MonoBehaviour {
    [SerializeField] private Button m_CastButton = null!;
    [SerializeField] private Image m_CooldownSweep = null!;
    [SerializeField] private float m_CooldownSeconds = 5f;

    private readonly DelayedCall m_CooldownCall = new();
    private readonly ThrottledCall m_BlockedFeedback = new();

    private float m_CooldownEndsAt;
    private bool m_IsReady = true;

    public event Action? Cast;

    private void OnEnable() {
        m_CastButton.onClick.AddListener(TryCast);
    }

    private void OnDisable() {
        m_CastButton.onClick.RemoveListener(TryCast);
        m_CooldownCall.Cancel();
        m_BlockedFeedback.Cancel();
    }

    private void TryCast() {
        if (!m_IsReady) {
            m_BlockedFeedback.Invoke(TimeSpan.FromSeconds(0.5), PlayBlockedFeedback);
            return;
        }

        m_IsReady = false;
        Cast?.Invoke();
        BeginCooldown();
    }

    private void Update() {
        if (m_IsReady) {
            return;
        }

        var remaining = (m_CooldownEndsAt - Time.time) / m_CooldownSeconds;
        m_CooldownSweep.fillAmount = Mathf.Clamp01(remaining);
    }

    private void BeginCooldown() {
        m_CooldownEndsAt = Time.time + m_CooldownSeconds;
        m_CooldownSweep.fillAmount = 1f;

        m_CooldownCall.Reschedule(TimeSpan.FromSeconds(m_CooldownSeconds), EndCooldown);
    }

    public void ResetCooldown() {
        m_CooldownCall.Cancel();
        EndCooldown();
    }

    private void EndCooldown() {
        m_CooldownSweep.fillAmount = 0f;
        m_CooldownSweep.color = Color.white;
        m_IsReady = true;
    }

    private void PlayBlockedFeedback() {
        if (!m_IsReady) {
            m_CooldownSweep.color = Color.red;
        }
    }
}
