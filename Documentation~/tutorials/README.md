---
title: Tutorials
description: Cross-feature walkthroughs that build a complete controller or gameplay system from several areas of the package at once.
order: 0
tags: [index, tutorials]
---

# Tutorials

The rest of this documentation is organized by feature area — one article per type or closely
related group of types. Tutorials go the other way: each one builds a single, complete piece of a
game (or, in one case, a desktop tool) end to end, pulling in whichever package features that piece
actually needs along the way. Read these after skimming the relevant area indexes, when you want to
see the primitives working together instead of in isolation.

Most of these are gameplay and game-UI scenarios; the debounced search tutorial covers a
desktop-tool search field, since the same async primitives serve both.

## Articles

| Article | What it builds |
|---|---|
| [Debounced search](debounced-search.md) | A search-as-you-type field for a desktop asset browser: `DelayedCall` debouncing, an `AsyncHandler` latest-wins query, an `ErrorOr`-returning service, and `Map` result shaping that keeps failures off the results event |
| [Artwork cache](artwork-cache.md) | A portrait-loading flow for a scrolling character roster: registering the asset manager, per-card `AssetHandle<Sprite>` swap-and-dispose, and sharing one sprite across views with `Clone()` |
| [Player stats HUD](player-stats-hud.md) | A health-and-score HUD with a real publisher/subscriber split: one `PlayerStats` model publishing `[Subscribable]` `Notifiable<T>` changes and a discrete `PriorityEvent`, and three independent widgets subscribing |
| [Ability cooldowns](ability-cooldowns.md) | An ability-bar slot: a `DelayedCall` cooldown gate, a `ThrottledCall` rate-limiting the blocked-cast feedback, and a radial sweep driven from `Update` |
| [Loot tables](loot-tables.md) | A weighted loot-drop system: `WeightedRandom<T>` rarity tiers, `Rand` for the drop gate and quantity, and a seeded `StateScope` for reproducible chests |
| [Turn order events](turn-order-events.md) | A turn-based combat phase system: a `PriorityEvent<T>` fired by a `TurnManager`, with status, AI, and UI systems subscribing at distinct priority tiers so they always run in order |
