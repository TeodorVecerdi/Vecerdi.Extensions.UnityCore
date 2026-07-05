---
title: Loot tables
description: Build a weighted loot-drop system with WeightedRandom for rarity tiers and Rand for drop chance and quantity, then make treasure chests reproducible with a seeded state scope.
order: 5
tags: [tutorials, random]
sources:
  - Random/WeightedRandom.cs
  - Random/Rand.cs
---

# Loot tables

When an enemy dies, the game decides whether anything drops, how much, and — the interesting part
— *which rarity*, with legendary items far rarer than common ones. That last decision is a weighted
random pick, and this tutorial builds a `LootTable` around
[`WeightedRandom<T>`](../utilities/random.md#weightedrandomt) for the rarity roll and
[`Rand`](../utilities/random.md) for the drop gate and quantity. Then it uses `Rand`'s
[state scopes](../utilities/random.md#scoped-reseeding) to make treasure chests *reproducible*:
every player who opens chest #42 in the same world sees the same loot, without storing that loot
anywhere.

## What you'll build

A loot table that rolls random drops for enemies and deterministic drops for seeded chests, from
one set of weighted pools:

```
enemy dies ─▶ Rand.Chance(dropChance)? ── no ──▶ nothing drops
                     │ yes
                     ▼
             Rand.RangeInclusive(1, maxDrops) times:
                 WeightedRandom<Rarity>.Next() ─▶ rarity tier
                 Rand.ListItem(pool[rarity])   ─▶ a specific item

chest #N opened ─▶ using (Rand.StateScope(chestSeed)) { …same rolls… }  ─▶ identical every time
```

<!-- CAPTURE: A game loot-drop popup or ground display after an enemy dies — two or three item
     icons with rarity-colored borders (e.g. a grey common, a blue rare, a gold legendary) and a
     gold amount. Crop to the drop display. -->
![A loot drop with mixed rarities](images/loot-tables-drop.png)

## 1. Model rarity tiers and item pools

Start with the rarity enum, a loot item, and a pool of items per rarity. Keep pools as arrays so
they can be handed straight to `Rand.ListItem`, which takes an `IList<T>`:

```csharp
using System.Collections.Generic;

namespace Game.Loot;

public enum Rarity {
    Common,
    Uncommon,
    Rare,
    Epic,
    Legendary,
}

public sealed record LootItem(string Id, Rarity Rarity);
```

The pools are just a `Dictionary<Rarity, LootItem[]>` the table is constructed with — one array of
candidate items per tier. The table picks a tier, then a specific item from that tier's array.

## 2. Weight the rarity tiers with WeightedRandom

`WeightedRandom<T>` takes the set of items and a parallel set of weights, precomputes a cumulative
distribution once, and returns a weighted pick from `Next()`. The weights don't have to sum to
anything in particular — the constructor normalizes them — so you can write them as readable
relative frequencies:

```csharp
using Vecerdi.Extensions.UnityCore.Random;

private readonly WeightedRandom<Rarity> m_RarityPicker = new(
    [Rarity.Common, Rarity.Uncommon, Rarity.Rare, Rarity.Epic, Rarity.Legendary],
    [60f, 25f, 10f, 4f, 1f]
);
```

Those weights read as "common is 60× as likely as legendary." A `Next()` call draws once from
`Rand`'s shared sequence and returns the tier whose cumulative bucket the draw lands in — common
about 60% of the time, legendary about 1%.

> [!WARNING]
> `WeightedRandom<T>` does not check that the elements and weights arrays are the same length, and
> it throws `ArgumentException` only when *no* weights are supplied at all. A mismatched pair
> produces a picker that throws `ArgumentOutOfRangeException` from `Next()` once a draw lands past
> the shorter array — keep the two lists in lockstep. If every weight is zero (or negative), the
> constructor falls back to a uniform distribution rather than dividing by zero.

## 3. Roll a drop

A full enemy drop is three `Rand` decisions wrapped around the rarity picker: a `Chance` gate for
whether anything drops, a `RangeInclusive` for how many items, and a `ListItem` pick within the
chosen tier's pool. `Rand.Chance` clamps out-of-range probabilities for you (`<= 0` never fires,
`>= 1` always fires), so a configured drop chance is safe to pass straight through:

```csharp
using System;
using System.Collections.Generic;
using Vecerdi.Extensions.UnityCore.Random;

public IReadOnlyList<LootItem> RollDrop() {
    if (!Rand.Chance(m_DropChance)) {
        return Array.Empty<LootItem>();
    }

    var count = Rand.RangeInclusive(1, m_MaxDrops);
    var drops = new List<LootItem>(count);
    for (var i = 0; i < count; i++) {
        var rarity = m_RarityPicker.Next();
        drops.Add(Rand.ListItem(m_ItemsByRarity[rarity]));
    }

    return drops;
}
```

`Rand.RangeInclusive(1, m_MaxDrops)` includes both ends, so a `m_MaxDrops` of 3 yields 1, 2, or 3.
`Rand.ListItem` picks a uniform element from the tier's array — the *rarity* is weighted, but once
a tier is chosen every item in it is equally likely. Each of these calls advances `Rand`'s shared
iteration counter, which is exactly what makes the next section's determinism work.

## 4. Make chests reproducible with a seeded scope

`Rand` is deterministic by design: it computes each value as a pure function of a seed and a call
counter, so fixing the seed fixes the entire sequence of rolls that follows. That's the mechanism
behind reproducible chests. Wrap the same rolls in `Rand.StateScope(chestSeed)` — an `IDisposable`
that swaps in `chestSeed`, resets the counter, and restores the caller's sequence on dispose — and
chest #42 yields identical loot on every machine and every reload, with nothing persisted but the
seed:

```csharp
public IReadOnlyList<LootItem> RollChest(int chestSeed) {
    using (Rand.StateScope(chestSeed)) {
        var count = Rand.RangeInclusive(2, 4);
        var drops = new List<LootItem>(count);
        for (var i = 0; i < count; i++) {
            var rarity = m_RarityPicker.Next();
            drops.Add(Rand.ListItem(m_ItemsByRarity[rarity]));
        }

        return drops;
    }
}
```

The scope covers `m_RarityPicker.Next()` too, because `WeightedRandom<T>.Next()` draws from the
same shared `Rand` sequence rather than an independent stream — so the rarity roll is reseeded
right alongside the count and item picks. That shared sequence is the whole reason a single
`StateScope` makes the *entire* roll reproducible. Outside the `using`, the caller's ordinary
non-deterministic sequence resumes untouched: the enemy drops in the previous step are unaffected
by any chest that was opened in between.

> [!TIP]
> Derive `chestSeed` from something stable and unique — a hash of the chest's world position, or a
> combination of a run seed and a chest id — so two different chests don't share loot while the
> same chest stays consistent. `Rand` also offers one-off `*Seeded` helpers (`RangeSeeded`,
> `ChanceSeeded`, and friends) for a single reproducible value without opening a scope.

<!-- CAPTURE: A treasure chest opened in-game showing its contents, with a small on-screen label
     or debug overlay indicating a fixed chest seed / id (to convey the "same seed, same loot"
     idea). Crop to the chest and its contents. -->
![A seeded treasure chest and its reproducible contents](images/loot-tables-chest.png)

## 5. A guaranteed bag, shuffled

Some drops aren't random at all — a first-clear reward that hands over one item of each of several
tiers, in a random *order* so the reveal animation isn't predictable. `Rand.Shuffle` does an
in-place Fisher–Yates shuffle on any `IList<T>`:

```csharp
public IReadOnlyList<LootItem> RollFirstClearBag() {
    var bag = new List<LootItem> {
        Rand.ListItem(m_ItemsByRarity[Rarity.Rare]),
        Rand.ListItem(m_ItemsByRarity[Rarity.Epic]),
        Rand.ListItem(m_ItemsByRarity[Rarity.Legendary]),
    };

    Rand.Shuffle(bag);
    return bag;
}
```

The tiers are fixed — the player always gets one rare, one epic, one legendary — but which slot
each lands in, and which specific item fills it, is randomized. This is the common shape for
pity-timer and milestone rewards, where the *contents* are guaranteed and only the presentation is
random.

## The complete loot table

The full class is available as a copyable file at
[`assets/LootTable.cs`](../assets/LootTable.cs).

```csharp
using System;
using System.Collections.Generic;
using Vecerdi.Extensions.UnityCore.Random;

namespace Game.Loot;

public enum Rarity {
    Common,
    Uncommon,
    Rare,
    Epic,
    Legendary,
}

public sealed record LootItem(string Id, Rarity Rarity);

public sealed class LootTable {
    private readonly WeightedRandom<Rarity> m_RarityPicker = new(
        [Rarity.Common, Rarity.Uncommon, Rarity.Rare, Rarity.Epic, Rarity.Legendary],
        [60f, 25f, 10f, 4f, 1f]
    );

    private readonly IReadOnlyDictionary<Rarity, LootItem[]> m_ItemsByRarity;
    private readonly float m_DropChance;
    private readonly int m_MaxDrops;

    public LootTable(IReadOnlyDictionary<Rarity, LootItem[]> itemsByRarity, float dropChance, int maxDrops) {
        m_ItemsByRarity = itemsByRarity;
        m_DropChance = dropChance;
        m_MaxDrops = maxDrops;
    }

    public IReadOnlyList<LootItem> RollDrop() {
        if (!Rand.Chance(m_DropChance)) {
            return Array.Empty<LootItem>();
        }

        var count = Rand.RangeInclusive(1, m_MaxDrops);
        var drops = new List<LootItem>(count);
        for (var i = 0; i < count; i++) {
            var rarity = m_RarityPicker.Next();
            drops.Add(Rand.ListItem(m_ItemsByRarity[rarity]));
        }

        return drops;
    }

    public IReadOnlyList<LootItem> RollChest(int chestSeed) {
        using (Rand.StateScope(chestSeed)) {
            var count = Rand.RangeInclusive(2, 4);
            var drops = new List<LootItem>(count);
            for (var i = 0; i < count; i++) {
                var rarity = m_RarityPicker.Next();
                drops.Add(Rand.ListItem(m_ItemsByRarity[rarity]));
            }

            return drops;
        }
    }

    public IReadOnlyList<LootItem> RollFirstClearBag() {
        var bag = new List<LootItem> {
            Rand.ListItem(m_ItemsByRarity[Rarity.Rare]),
            Rand.ListItem(m_ItemsByRarity[Rarity.Epic]),
            Rand.ListItem(m_ItemsByRarity[Rarity.Legendary]),
        };

        Rand.Shuffle(bag);
        return bag;
    }
}
```

## Where to go next

- [Random](../utilities/random.md) — the full `Rand` surface (`Gaussian`, `ColorHSV`, unit
  vectors), the `WeightedRandom<T>` internals, custom `IRandomProvider`s, and every `*Seeded`
  helper.
- [Ability cooldowns](ability-cooldowns.md) — another gameplay-systems tutorial, pairing timing
  primitives with a UI slot.
- [Player stats HUD](player-stats-hud.md) — publish the rolled loot as an event a pickup toast and
  an inventory both react to.
