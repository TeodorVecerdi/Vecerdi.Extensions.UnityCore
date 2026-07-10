---
title: Utilities
description: A toolbox of small, self-contained helpers -- deterministic random, caching, optional/mutable value wrappers, text building, language codes, keyboard shortcuts, play mode hooks, runtime polyfills, and thread-safe application paths.
order: 0
tags: [index, utilities]
---

# Utilities

The utilities area has no unifying theme: it is where the package's small, self-contained
helpers live because none of them is large enough to justify its own area. Each article stands
alone — read the ones your project needs and skip the rest.

Most of these are plain code you call directly (`Rand`, the caches, `ValueStringBuilder`,
`LanguageCodeConverter`). A few are Inspector-first (`OptionalValue`) or exist to be wired up
once during startup and then forgotten (`KeyboardShortcuts`, `PlayModeManager`). The polyfills
are the odd ones out: you never call them by name, they just make an older runtime API surface
available.

## Articles

| Article | What it covers |
|---|---|
| [Random](random.md) | `Rand`, the globally seeded deterministic RNG; `IRandomProvider`; `WeightedRandom<T>` |
| [Caching](caching.md) | `InMemoryCache<TKey, TValue>` (TTL, lazy eviction) and `SingleValueCache<TValue>` |
| [Value containers](value-containers.md) | `Box<T>`, a mutable reference cell; `OptionalValue<T>`, a toggleable optional field |
| [Text utilities](text-utilities.md) | `ValueStringBuilder`, a stack/pooled-buffer string builder; `HexConverter` |
| [Language codes](language-codes.md) | `LanguageCodeConverter` — ISO 639-2/639-1 conversions |
| [Keyboard shortcuts](keyboard-shortcuts.md) | `KeyboardShortcuts`, the DI-free static accessor for the shortcuts system |
| [Play mode](play-mode.md) | `PlayModeManager` — editor enter/exit play mode cleanup hooks |
| [Polyfills and hacks](polyfills-and-hacks.md) | Runtime API polyfills such as `StreamPolyfills.ReadExactly` |
| [Unity paths](unity-paths.md) | `UnityPaths` — main-thread-only application paths captured at startup, readable from any thread |
