---
title: Turn order events
description: Build a turn-based combat phase system where several systems react to each turn in a guaranteed order using PriorityEvent, priority tiers, and the [Subscribable] generator.
order: 6
tags: [tutorials, events]
sources:
  - Events/
---

# Turn order events

At the start of every combat turn, several independent systems have to run, and the order is not
negotiable: status effects have to tick *before* the AI decides its move (poison might kill the
unit first), and the UI banner has to update *after* both, so it reflects the settled state. A raw
C# `event` runs its handlers in subscription order, which is an accident of scene load order — the
wrong thing to hang combat correctness on. This tutorial builds a `TurnManager` around a
[`PriorityEvent<T>`](../events/priority-events.md), where each subscriber registers with an
explicit priority and invocation runs them in that order regardless of who subscribed first.

## What you'll build

One publisher that fires a turn event, and three systems that subscribe at distinct priority tiers
so they always run in the same relative order:

```
TurnManager.BeginTurn() ─▶ TurnStarted.InvokeEvent(context)
                                │  (runs handlers low priority ▸ high)
        priority 0  ───────────┼─▶ StatusEffectSystem  (tick poison, expire buffs)
        priority 100 ──────────┼─▶ EnemyAiSystem        (choose a move on the settled board)
        priority 200 ──────────┴─▶ TurnBannerUi         (show "Turn N", reflecting final state)
```

Lower numbers run first, so the tiers read top to bottom in execution order. Nothing depends on
scene hierarchy or `Awake` timing.

<!-- CAPTURE: A turn-based / tactics combat scene mid-battle with a "Turn N" banner visible at the
     top and unit status icons (e.g. a poison tick) on a combatant. Crop to include the banner and
     at least one unit with a status effect. -->
![A combat turn beginning with status effects and a turn banner](images/turn-order-events-combat.png)

## 1. The publisher: a turn manager that fires an ordered event

`TurnManager` owns the event. The turn signal carries a small context — the turn number and which
combatant is acting — and lives in a `PriorityEvent<TurnContext>` field exposed through
`[Subscribable]`, so the class is `partial`:

```csharp
using UnityEngine;
using Vecerdi.Extensions.UnityCore;
using Vecerdi.Extensions.UnityCore.Events;

namespace Game.Combat;

public readonly record struct TurnContext(int TurnNumber, int ActiveCombatantId, bool IsEnemy);

public sealed partial class TurnManager : MonoBehaviour {
    [Subscribable] private readonly PriorityEvent<TurnContext> m_TurnStarted = new();

    private int m_TurnNumber;

    public void BeginTurn(int activeCombatantId, bool isEnemy) {
        var context = new TurnContext(++m_TurnNumber, activeCombatantId, isEnemy);
        m_TurnStarted.InvokeEvent(context);
    }
}
```

> [!WARNING]
> `[Subscribable]` comes from the companion analyzer package
> (`Vecerdi.Extensions.UnityCore.Analyzers`) and only adds members to a `partial` class; the
> attribute itself lives in the `Vecerdi.Extensions.UnityCore` namespace, so that using is
> required even though there's no runtime assembly to reference. See
> [the generator section](../events/priority-events.md#the-subscribable-generator).

The generated property is `TurnStarted`, typed `ISubscribable<TurnContext>` — the `m_` prefix
stripped, and no `Changed` suffix because this is a plain `PriorityEvent`, not a `Notifiable<T>`.
`InvokeEvent` stays private to the manager: `ISubscribable<T>` only lets callers subscribe, so no
system can fire a turn but the manager itself.

## 2. Name the priority tiers

Rather than scatter magic numbers across three files, define the tiers as constants the subscribers
share. Spacing them out (0, 100, 200) leaves room to slot a new system between two existing ones
later without renumbering:

```csharp
namespace Game.Combat;

public static class TurnPriority {
    public const int StatusEffects = 0;
    public const int Ai = 100;
    public const int Ui = 200;
}
```

## 3. The three systems, in order

Each system is its own component that references the manager in the Inspector and subscribes at its
tier. **Status effects** run first, at priority 0:

```csharp
using UnityEngine;

namespace Game.Combat;

public sealed class StatusEffectSystem : MonoBehaviour {
    [SerializeField] private TurnManager m_TurnManager = null!;

    private void OnEnable() {
        m_TurnManager.TurnStarted.Subscribe(OnTurnStarted, TurnPriority.StatusEffects);
    }

    private void OnDisable() {
        m_TurnManager.TurnStarted.Unsubscribe(OnTurnStarted);
    }

    private void OnTurnStarted(TurnContext context) {
        // Tick damage-over-time, decrement buff durations, maybe kill the active unit.
        Debug.Log($"[Turn {context.TurnNumber}] Status effects tick for combatant {context.ActiveCombatantId}.");
    }
}
```

`Subscribe(handler, priority)` is the explicit form; the `+=` operator that
[the priority events guide](../events/priority-events.md#subscribing-and-unsubscribing) shows
subscribes at priority 0, which is fine only when order doesn't matter. Here it does, so every
system passes its tier explicitly. **The AI** runs next, at priority 100, and only acts on enemy
turns — by which point status effects have already resolved:

```csharp
using UnityEngine;

namespace Game.Combat;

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

        // Choose a move against the board as it stands after status effects resolved.
        Debug.Log($"[Turn {context.TurnNumber}] Enemy {context.ActiveCombatantId} chooses a move.");
    }
}
```

**The UI banner** runs last, at priority 200, so the text it shows reflects a fully settled turn:

```csharp
using TMPro;
using UnityEngine;

namespace Game.Combat;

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
```

All three subscribe to the same event, but `BeginTurn` always runs them status → AI → UI, because
the `PriorityEvent` sorts by priority before invoking — not by which component happened to enable
first.

<!-- CAPTURE: The Unity Console after one BeginTurn call, showing the three log lines in order:
     status effects, then enemy move, then (if you log the banner too) the UI update — evidence
     the tiers run in priority order. Crop to the three consecutive log lines. -->
![The console showing handlers running in priority order](images/turn-order-events-console.png)

## 4. Equal priority is not an ordering

Two handlers at the *same* priority run in an order the package does not guarantee. The test suite
happens to see subscription order today, but that falls out of the current sort implementation
rather than being a promise — so never lean on it. If two reactions must be ordered relative to
each other, give them different priorities:

```csharp
// WRONG if burning must resolve after poison: same tier, order undefined.
m_TurnManager.TurnStarted.Subscribe(TickPoison, TurnPriority.StatusEffects);
m_TurnManager.TurnStarted.Subscribe(TickBurning, TurnPriority.StatusEffects);

// RIGHT: distinct tiers make the order explicit and stable.
m_TurnManager.TurnStarted.Subscribe(TickPoison, TurnPriority.StatusEffects);
m_TurnManager.TurnStarted.Subscribe(TickBurning, TurnPriority.StatusEffects + 1);
```

The rule of thumb: a priority number is a promise about running *before or after another tier*,
never a tiebreaker within one. When two handlers genuinely don't care about their mutual order —
two unrelated analytics hooks, say — sharing a tier is fine; it's only a bug when you *assumed* an
order the event never promised.

## 5. A one-shot subscriber that removes itself

A first-turn tutorial hint needs to fire once and never again. Unsubscribing from *inside* a
handler is safe: the `PriorityEvent` defers the actual removal until the current invocation
finishes, so it neither corrupts the in-progress dispatch nor throws:

```csharp
using UnityEngine;

namespace Game.Combat;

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
        m_TurnManager.TurnStarted.Unsubscribe(OnFirstTurn); // deferred until this invocation ends
    }

    private void ShowHint() {
        Debug.Log("Tip: status effects resolve before enemies act.");
    }
}
```

Removal takes effect after the current turn's dispatch completes, so the hint runs exactly once and
is gone by the next turn. Subscribing during an invocation is also safe but logs a warning and only
takes effect on the *next* invocation — see
[mutating during invocation](../events/priority-events.md#mutating-during-invocation) for the full
rules, including that a throwing handler skips every handler after it and propagates to
`InvokeEvent`.

## The complete system

The publisher, the priority tiers, and all four subscribers are collected in
[`assets/TurnOrder.cs`](../assets/TurnOrder.cs). The publisher and tiers:

```csharp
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
```

## Where to go next

- [Priority events](../events/priority-events.md) — the full `PriorityEvent` family, the
  `ISubscribable`/`IInvokable` split, invocation-time mutation, and thread-safety notes.
- [Player stats HUD](player-stats-hud.md) — the companion events tutorial, using `Notifiable<T>`
  for value state where the *order* of subscribers doesn't matter.
- [Notifiable](../events/notifiable.md) — when the thing you're publishing is a changing value
  rather than a discrete phase signal.
