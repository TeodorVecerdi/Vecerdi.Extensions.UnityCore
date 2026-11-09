---
title: Companion Files
description: Copyable, compile-verified source files extracted from the documentation's larger listings.
order: 98
tags: [meta]
---

# Companion files

These are the complete, copyable versions of the larger code listings in the articles. Each
file carries all of its using directives and a header naming the article it belongs to, and has
been compile-verified inside a consumer assembly of the host project. Unity ignores everything
under `Documentation~`, so nothing here compiles in place — copy a file into your project and
adjust names.

| File | From article | What it is |
|---|---|---|
| [`FriendPresenceCard.cs`](FriendPresenceCard.cs) | [Your first service](../getting-started/first-service.md) | The complete walkthrough result: result-returning service, latest-wins load guard, `[Subscribable]` notifiable, fade-in, and a subscriber |
| [`FileAudioClipLoader.cs`](FileAudioClipLoader.cs) | [Keys and loaders](../asset-management/keys-and-loaders.md) | A custom `IAssetKey`/`IAssetLoader` pair for loading audio clips from disk |
| [`PlayerStatsHud.cs`](PlayerStatsHud.cs) | [Player stats HUD](../tutorials/player-stats-hud.md) | A `[Subscribable]` stats model publishing `Notifiable<T>` changes and a `PriorityEvent`, with three independent HUD widgets subscribing |
| [`AbilitySlot.cs`](AbilitySlot.cs) | [Ability cooldowns](../tutorials/ability-cooldowns.md) | An ability-bar slot: a `DelayedCall` cooldown gate, a `ThrottledCall` blocked-cast feedback limiter, and a radial sweep driven from `Update` |
| [`LootTable.cs`](LootTable.cs) | [Loot tables](../tutorials/loot-tables.md) | A weighted loot-drop table: `WeightedRandom<T>` rarity tiers, `Rand` rolls, and a seeded `StateScope` for reproducible chests |
| [`TurnOrder.cs`](TurnOrder.cs) | [Turn order events](../tutorials/turn-order-events.md) | A `TurnManager` firing a `PriorityEvent`, with status/AI/UI systems and a one-shot hint subscribing at distinct priority tiers |
