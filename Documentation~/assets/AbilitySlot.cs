// Companion file for the "Ability cooldowns" tutorial:
// Documentation~/tutorials/ability-cooldowns.md
//
// An ability-bar slot: DelayedCall owns the authoritative "ready again" flip, ThrottledCall
// rate-limits the blocked-cast feedback, and a LitMotion tween sweeps the radial cooldown
// overlay. Requires LitMotion and UniTask (via the package's Async structs).

using System;
using LitMotion;
using UnityEngine;
using UnityEngine.UI;
using Vecerdi.Extensions.UnityCore.Async;
using Vecerdi.Extensions.UnityCore.Tweening;

namespace Game.Abilities;

public sealed class AbilitySlot : MonoBehaviour {
    [SerializeField] private Button m_CastButton = null!;
    [SerializeField] private Image m_CooldownSweep = null!;
    [SerializeField] private float m_CooldownSeconds = 5f;

    private readonly DelayedCall m_CooldownCall = new();
    private readonly ThrottledCall m_BlockedFeedback = new();

    private MotionHandle m_SweepHandle;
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

    private void BeginCooldown() {
        if (m_SweepHandle.IsActive()) {
            m_SweepHandle.Cancel();
        }

        m_CooldownSweep.fillAmount = 1f;
        m_SweepHandle = LMotion.Create(1f, 0f, m_CooldownSeconds)
            .WithDefaults()
            .WithEase(Ease.Linear)
            .Bind(m_CooldownSweep, static (value, sweep) => sweep.fillAmount = value)
            .AddTo(m_CooldownSweep);

        m_CooldownCall.Reschedule(TimeSpan.FromSeconds(m_CooldownSeconds), () => m_IsReady = true);
    }

    public void ResetCooldown() {
        m_CooldownCall.Cancel();
        if (m_SweepHandle.IsActive()) {
            m_SweepHandle.Cancel();
        }

        m_CooldownSweep.fillAmount = 0f;
        m_CooldownSweep.color = Color.white;
        m_IsReady = true;
    }

    private void PlayBlockedFeedback() {
        if (m_SweepHandle.IsActive()) {
            m_CooldownSweep.color = Color.red;
        }
    }
}
