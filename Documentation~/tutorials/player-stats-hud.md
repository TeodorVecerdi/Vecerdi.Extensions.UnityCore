---
title: Player stats HUD
description: Build a health-and-score HUD where one stats model publishes changes and several independent HUD widgets subscribe, using Notifiable, a discrete PriorityEvent, and the [Subscribable] generator.
order: 3
tags: [tutorials, events]
sources:
  - Notifiable/
  - Events/
---

# Player stats HUD

A player's health and score are read in more than one place at once: a health bar fills and
drains, a number in the corner counts up, a red vignette creeps in when things get dire, a damage
number pops when a hit lands. None of those widgets should poll the player every frame, and none
of them should know about each other. This tutorial builds a `PlayerStats` model that *publishes*
its changes and a set of HUD widgets that *subscribe* to them — a genuine publisher/subscriber
split — using [`Notifiable<T>`](../events/notifiable.md) for values that change, a
[`PriorityEvent<T>`](../events/priority-events.md) for a discrete thing that happens, and the
[`[Subscribable]`](../events/priority-events.md#the-subscribable-generator) generator to expose
both without hand-writing the boilerplate.

## What you'll build

One model and three unrelated subscribers, wired only through the model's public event surface:

```
                     ┌─▶ HealthBarWidget   (subscribes HealthChanged)
PlayerStats ─────────┼─▶ ScoreLabelWidget  (subscribes ScoreChanged)
  (the publisher)    └─▶ DamageFlashWidget (subscribes DamageTaken)

ApplyDamage(int) ─▶ m_Health.Value = …   ─▶ HealthChanged fires ─▶ health bar redraws
                 └─ m_DamageTaken.InvokeEvent(amount) ─▶ DamageTaken fires ─▶ flash plays
```

The rule that makes it clean: **the publisher never subscribes to its own events.** It only
raises them. Everything that reacts lives in a separate component. (An earlier version of this
tutorial had one class both publish *and* subscribe to the same notifiable — nobody structures
real code that way, and it hid the whole point of the API.)

<!-- CAPTURE: A game HUD overlaid on gameplay: a health bar (partly depleted) in one corner and a
     score counter in another. Crop to include both HUD elements and enough of the scene to read
     as in-game. -->
![A health bar and score counter over gameplay](images/player-stats-hud-overview.png)

## 1. The publisher: a stats model that raises changes

`PlayerStats` owns the numbers. Health and score live in `Notifiable<int>` fields so that setting
one raises a change event, and the discrete "took a hit" signal lives in a `PriorityEvent<int>`
carrying the damage amount. Marking each field `[Subscribable]` generates the public,
subscribe-only property for it — which is why the class is `partial`:

```csharp
using UnityEngine;
using Vecerdi.Extensions.UnityCore;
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
```

> [!WARNING]
> `[Subscribable]` is emitted by a companion analyzer package
> (`Vecerdi.Extensions.UnityCore.Analyzers`), and it only adds members to a class declared
> `partial` — `PlayerStats` has to stay `partial`. The analyzer reports a diagnostic with a code
> fix if you forget. The generated members also need the `Vecerdi.Extensions.UnityCore` using for
> the attribute itself, since the package's own global usings don't apply to your code.

The generated names follow the field name with its `m_` prefix stripped, and for a
`Notifiable<T>` field the generator appends `Changed`:

| Field | Generated property | Type |
|---|---|---|
| `m_Health` | `HealthChanged` | `ISubscribable<int>` |
| `m_Score` | `ScoreChanged` | `ISubscribable<int>` |
| `m_DamageTaken` | `DamageTaken` | `ISubscribable<int>` |

`HealthChanged`/`ScoreChanged` come from the `Notifiable<T>` fields; `DamageTaken` comes from the
`PriorityEvent<int>` directly (no `Changed` suffix — that suffix is a notifiable-only rule). All
three are `ISubscribable<int>`, so subscribers use them identically.

## 2. State versus event: two kinds of thing to publish

`ApplyDamage` deliberately raises *two* things, and the difference is worth internalizing because
it decides which API you reach for:

- `m_Health.Value = …` is a **state change**. The notifiable holds the current health; a
  subscriber gets the new value and can also read the current value at any time through the
  `Health` getter. Setting it to a value equal to the current one is a no-op — `Notifiable<T>`
  compares with `Equals` first — so re-applying zero damage, or healing at full health, doesn't
  spuriously redraw the bar.
- `m_DamageTaken.InvokeEvent(amount)` is a **discrete event**. It carries the amount of *this* hit
  and fires every time, even for repeated equal amounts, because "took 5 damage" happening twice
  is two events, not one. There's no "current value" to read — the event exists only at the moment
  it fires.

A health bar wants the state (draw the current fraction). A damage-number popup wants the event
(spawn one number per hit). Modeling each with the right primitive is what keeps the subscribers
trivial.

## 3. First subscriber: the health bar

`HealthBarWidget` is a separate component that references the model in the Inspector and reacts to
`HealthChanged`. The one subtlety every value subscriber shares: subscribing only tells you about
*future* changes, so a widget enabled after the player already took damage must read the current
value once on enable to start correct:

```csharp
using UnityEngine;
using UnityEngine.UI;

namespace Game.Hud;

public sealed class HealthBarWidget : MonoBehaviour {
    [SerializeField] private PlayerStats m_Stats = null!;
    [SerializeField] private Image m_FillImage = null!;

    private void OnEnable() {
        m_Stats.HealthChanged += OnHealthChanged;
        OnHealthChanged(m_Stats.Health); // sync to the value that already exists
    }

    private void OnDisable() {
        m_Stats.HealthChanged -= OnHealthChanged;
    }

    private void OnHealthChanged(int health) {
        m_FillImage.fillAmount = m_Stats.MaxHealth > 0 ? health / (float)m_Stats.MaxHealth : 0f;
    }
}
```

The `+=` operator works because `HealthChanged` is an `ISubscribable<int>`, whose `+`/`-`
operators the generated no-op setter lets the compiler write back — see
[the generator section](../events/priority-events.md#the-subscribable-generator) for why that
setter exists. Subscribing in `OnEnable` and unsubscribing in `OnDisable` is the standard
lifetime pairing; it keeps the widget from holding the model alive or reacting while disabled.

## 4. A second subscriber on the discrete event

The damage flash reacts to `DamageTaken`, not `HealthChanged` — it cares that a hit *landed*, not
what the health total now is. It's completely independent of the health bar and knows nothing
about it:

```csharp
using System;
using Cysharp.Threading.Tasks;
using LitMotion;
using UnityEngine;
using UnityEngine.UI;
using Vecerdi.Extensions.UnityCore.Async;
using Vecerdi.Extensions.UnityCore.Tweening;

namespace Game.Hud;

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

        m_FlashOverlay.color = new Color(1f, 0f, 0f, 0.4f);
        await LMotion.Create(0.4f, 0f, 0.25f)
            .WithDefaults()
            .Bind(m_FlashOverlay, static (alpha, overlay) => overlay.color = new Color(1f, 0f, 0f, alpha))
            .ToUniTask(cancellationToken);
    }
}
```

The `AsyncHandler` scope means a second hit landing mid-flash cancels the fading motion of the
first and restarts from full — the same latest-wins guard the [artwork cache](artwork-cache.md)
and [debounced search](debounced-search.md) tutorials use, here applied to an animation instead of
a load. Two subscribers now react to one `ApplyDamage` call in whatever order they happened to
subscribe, which is fine: nothing here depends on the health bar redrawing before or after the
flash plays. When a relative order *does* matter, that's what priorities are for — the
[turn order events](turn-order-events.md) tutorial builds on exactly that.

<!-- CAPTURE: The gameplay HUD at the instant a hit lands — the red damage-flash overlay visible
     across the screen and the health bar mid-drain. Crop to the full HUD so the flash reads. -->
![The screen flashing red as a hit lands](images/player-stats-hud-damage-flash.png)

## 5. Third subscriber: the score label

The score label is the simplest case — a value subscriber with nothing to animate. It also shows
the equality no-op paying off: `AddScore(0)` (a pickup worth nothing, a combo that didn't build)
sets `Value` to the same number and `ScoreChanged` never fires, so the label doesn't rebuild its
text for a change that wasn't one:

```csharp
using TMPro;
using UnityEngine;

namespace Game.Hud;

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
```

<!-- CAPTURE: The score counter widget close up, showing a formatted number (e.g. "12,500").
     Crop tightly to the score label. -->
![The score counter showing a formatted total](images/player-stats-hud-score.png)

## The complete listing

All four types are collected in a single copyable file:
[`assets/PlayerStatsHud.cs`](../assets/PlayerStatsHud.cs). The publisher and its three subscribers,
verbatim:

```csharp
using System;
using Cysharp.Threading.Tasks;
using LitMotion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Vecerdi.Extensions.UnityCore;
using Vecerdi.Extensions.UnityCore.Async;
using Vecerdi.Extensions.UnityCore.Events;
using Vecerdi.Extensions.UnityCore.Notifiable;
using Vecerdi.Extensions.UnityCore.Tweening;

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

        m_FlashOverlay.color = new Color(1f, 0f, 0f, 0.4f);
        await LMotion.Create(0.4f, 0f, 0.25f)
            .WithDefaults()
            .Bind(m_FlashOverlay, static (alpha, overlay) => overlay.color = new Color(1f, 0f, 0f, alpha))
            .ToUniTask(cancellationToken);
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
```

## Where to go next

- [Notifiable](../events/notifiable.md) — the full `Notifiable<T>` surface, equality semantics,
  `SetValueAndForceNotify`, and exposing `IReadOnlyNotifiable<T>` when subscribers should read the
  value but never write it.
- [Priority events](../events/priority-events.md) — the `ISubscribable`/`IInvokable` split, the
  `[Subscribable]` naming rules in full, and what happens when handlers mutate the subscriber list
  mid-invocation.
- [Turn order events](turn-order-events.md) — the next tutorial, where subscriber *order* is the
  whole point and priorities earn their keep.
