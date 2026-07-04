---
title: Tutorials
description: Cross-feature walkthroughs that build a complete controller from several areas of the package at once.
order: 0
tags: [index, tutorials]
---

# Tutorials

The rest of this documentation is organized by feature area — one article per type or closely
related group of types. Tutorials go the other way: each one builds a single, complete piece of
UI end to end, pulling in whichever package features that UI actually needs along the way. Read
these after skimming the relevant area indexes, when you want to see the primitives working
together instead of in isolation.

## Articles

| Article | What it builds |
|---|---|
| [Debounced search](debounced-search.md) | A search-as-you-type controller: `DelayedCall` debouncing, an `AsyncHandler` latest-wins query, an `ErrorOr`-returning service, and awaited-LINQ result shaping |
| [Artwork cache](artwork-cache.md) | A poster-loading flow for a scrolling card list: registering the asset manager, per-card `AssetHandle<Sprite>` swap-and-dispose, and sharing one sprite across views with `Clone()` |
| [Reactive panel state](reactive-panel-state.md) | A settings-panel state model: a `[Subscribable]`-exposed `Notifiable<T>`, priority-ordered reactions, an exclusive keyboard-shortcut context, and a fade animation through `AsFadeable` |
