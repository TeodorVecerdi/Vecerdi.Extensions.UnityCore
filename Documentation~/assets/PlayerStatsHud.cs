// Companion file for the "Player stats HUD" tutorial:
// Documentation~/tutorials/player-stats-hud.md
//
// A stats model that publishes changes (PlayerStats) and three independent HUD widgets that
// subscribe to them, wired only through the model's public [Subscribable]-generated events.
// Requires the Vecerdi.Extensions.UnityCore.Analyzers package for the [Subscribable] generator,
// TextMeshPro, and UniTask.

using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Vecerdi.Extensions.UnityCore;
using Vecerdi.Extensions.UnityCore.Async;
using Vecerdi.Extensions.UnityCore.Events;
using Vecerdi.Extensions.UnityCore.Notifiable;

namespace Game.Hud;

public sealed partial class PlayerStats : MonoBehaviour {
    [SerializeField] private int m_MaxHealth = 100;

    [Subscribable] private readonly Notifiable<int> m_Health = new(100);
    [Subscribable] private readonly Notifiable<int> m_Score = new(0);
    [Subscribable] private readonly PriorityEvent<int> m_DamageTaken = new();

    public int Health => m_Health.Value;
    public int Score => m_Score.Value;
    public int MaxHealth => m_MaxHealth;

    public void ApplyDamage(int amount) {
        if (amount <= 0) {
            return;
        }

        m_Health.Value = Mathf.Max(0, m_Health.Value - amount);
        m_DamageTaken.InvokeEvent(amount);
    }

    public void Heal(int amount) {
        if (amount <= 0) {
            return;
        }

        m_Health.Value = Mathf.Min(m_MaxHealth, m_Health.Value + amount);
    }

    public void AddScore(int points) {
        m_Score.Value += points;
    }
}

public sealed class HealthBarWidget : MonoBehaviour {
    [SerializeField] private PlayerStats m_Stats = null!;
    [SerializeField] private Image m_FillImage = null!;

    private void OnEnable() {
        m_Stats.HealthChanged += OnHealthChanged;
        OnHealthChanged(m_Stats.Health);
    }

    private void OnDisable() {
        m_Stats.HealthChanged -= OnHealthChanged;
    }

    private void OnHealthChanged(int health) {
        m_FillImage.fillAmount = m_Stats.MaxHealth > 0 ? health / (float)m_Stats.MaxHealth : 0f;
    }
}

public sealed class DamageFlashWidget : MonoBehaviour {
    [SerializeField] private PlayerStats m_Stats = null!;
    [SerializeField] private Image m_FlashOverlay = null!;

    private readonly AsyncHandler m_FlashHandler = new();

    private void OnEnable() {
        m_Stats.DamageTaken += OnDamageTaken;
    }

    private void OnDisable() {
        m_Stats.DamageTaken -= OnDamageTaken;
        m_FlashHandler.Cancel();
    }

    private void OnDamageTaken(int amount) {
        PlayFlashAsync().Forget();
    }

    private async UniTaskVoid PlayFlashAsync() {
        using var scope = m_FlashHandler.Create(destroyCancellationToken);
        var cancellationToken = scope.Token;

        const float StartAlpha = 0.4f;
        const float Duration = 0.25f;

        for (var elapsed = 0f; elapsed < Duration; elapsed += Time.deltaTime) {
            var alpha = Mathf.Lerp(StartAlpha, 0f, elapsed / Duration);
            m_FlashOverlay.color = new Color(1f, 0f, 0f, alpha);
            await UniTask.Yield(cancellationToken);
        }

        m_FlashOverlay.color = new Color(1f, 0f, 0f, 0f);
    }
}

public sealed class ScoreLabelWidget : MonoBehaviour {
    [SerializeField] private PlayerStats m_Stats = null!;
    [SerializeField] private TMP_Text m_Label = null!;

    private void OnEnable() {
        m_Stats.ScoreChanged += OnScoreChanged;
        OnScoreChanged(m_Stats.Score);
    }

    private void OnDisable() {
        m_Stats.ScoreChanged -= OnScoreChanged;
    }

    private void OnScoreChanged(int score) {
        m_Label.text = score.ToString("N0");
    }
}
