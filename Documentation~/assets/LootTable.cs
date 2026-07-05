// Companion file for the "Loot tables" tutorial:
// Documentation~/tutorials/loot-tables.md
//
// A weighted loot-drop system: WeightedRandom picks the rarity tier, Rand gates the drop and
// picks quantity and specific items, and a seeded StateScope makes chest loot reproducible.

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
