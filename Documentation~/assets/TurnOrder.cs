// Companion file for the "Turn order events" tutorial:
// Documentation~/tutorials/turn-order-events.md
//
// A turn-based combat phase system: TurnManager fires an ordered PriorityEvent, and three systems
// plus a one-shot hint subscribe at distinct priority tiers so they always run in a fixed order.
// Requires the Vecerdi.Extensions.UnityCore.Analyzers package for [Subscribable], and TextMeshPro.

using TMPro;
using UnityEngine;
using Vecerdi.Extensions.UnityCore;
using Vecerdi.Extensions.UnityCore.Events;

namespace Game.Combat;

public readonly record struct TurnContext(int TurnNumber, int ActiveCombatantId, bool IsEnemy);

public static class TurnPriority {
    public const int StatusEffects = 0;
    public const int Ai = 100;
    public const int Ui = 200;
}

public sealed partial class TurnManager : MonoBehaviour {
    [Subscribable] private readonly PriorityEvent<TurnContext> m_TurnStarted = new();

    private int m_TurnNumber;

    public void BeginTurn(int activeCombatantId, bool isEnemy) {
        var context = new TurnContext(++m_TurnNumber, activeCombatantId, isEnemy);
        m_TurnStarted.InvokeEvent(context);
    }
}

public sealed class StatusEffectSystem : MonoBehaviour {
    [SerializeField] private TurnManager m_TurnManager = null!;

    private void OnEnable() {
        m_TurnManager.TurnStarted.Subscribe(OnTurnStarted, TurnPriority.StatusEffects);
    }

    private void OnDisable() {
        m_TurnManager.TurnStarted.Unsubscribe(OnTurnStarted);
    }

    private void OnTurnStarted(TurnContext context) {
        Debug.Log($"[Turn {context.TurnNumber}] Status effects tick for combatant {context.ActiveCombatantId}.");
    }
}

public sealed class EnemyAiSystem : MonoBehaviour {
    [SerializeField] private TurnManager m_TurnManager = null!;

    private void OnEnable() {
        m_TurnManager.TurnStarted.Subscribe(OnTurnStarted, TurnPriority.Ai);
    }

    private void OnDisable() {
        m_TurnManager.TurnStarted.Unsubscribe(OnTurnStarted);
    }

    private void OnTurnStarted(TurnContext context) {
        if (!context.IsEnemy) {
            return;
        }

        Debug.Log($"[Turn {context.TurnNumber}] Enemy {context.ActiveCombatantId} chooses a move.");
    }
}

public sealed class TurnBannerUi : MonoBehaviour {
    [SerializeField] private TurnManager m_TurnManager = null!;
    [SerializeField] private TMP_Text m_BannerLabel = null!;

    private void OnEnable() {
        m_TurnManager.TurnStarted.Subscribe(OnTurnStarted, TurnPriority.Ui);
    }

    private void OnDisable() {
        m_TurnManager.TurnStarted.Unsubscribe(OnTurnStarted);
    }

    private void OnTurnStarted(TurnContext context) {
        m_BannerLabel.text = context.IsEnemy ? $"Enemy Turn {context.TurnNumber}" : $"Your Turn {context.TurnNumber}";
    }
}

public sealed class FirstTurnHint : MonoBehaviour {
    [SerializeField] private TurnManager m_TurnManager = null!;

    private void OnEnable() {
        m_TurnManager.TurnStarted.Subscribe(OnFirstTurn, TurnPriority.Ui + 1);
    }

    private void OnDisable() {
        m_TurnManager.TurnStarted.Unsubscribe(OnFirstTurn);
    }

    private void OnFirstTurn(TurnContext context) {
        ShowHint();
        m_TurnManager.TurnStarted.Unsubscribe(OnFirstTurn);
    }

    private void ShowHint() {
        Debug.Log("Tip: status effects resolve before enemies act.");
    }
}
