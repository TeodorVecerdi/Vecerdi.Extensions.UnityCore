---
title: Vecerdi.Extensions.UnityCore Documentation
description: Documentation index for the Vecerdi.Extensions.UnityCore Unity package.
order: 0
tags: [index]
---

# Vecerdi.Extensions.UnityCore documentation

Vecerdi.Extensions.UnityCore is the foundation layer of the Vecerdi.* Unity packages:
result-based error handling, a ref-counted async asset manager, priority-ordered events and
change notification, fixed-capacity collections, LitMotion tweening conventions, and a broad
set of extensions, polyfills, and editor tooling. Everything built on top — including
Vecerdi.Extensions.UI and the games and apps that depend on it — consumes these primitives. This
index maps the documentation; if you are new, start with
[Getting Started](getting-started/index.md).

## Areas

| Area | What lives there |
|---|---|
| [Getting started](getting-started/index.md) | Installation, dependencies, and a tour of the package's layers |
| [Errors](errors/index.md) | `ErrorOr<T>` results and the `Error` record — failures as values |
| [Asset management](asset-management/index.md) | The ref-counted async asset manager: handles, keys, loaders |
| [Async](async/index.md) | Cancellation scopes, delayed and throttled calls, awaited-LINQ helpers |
| [Events](events/index.md) | Priority-ordered events, `Notifiable<T>` change notification, the `[Subscribable]` generator |
| [Collections](collections/index.md) | `CircularBuffer<T>`, `ChunkedList<T>`, and collection helpers |
| [Extensions](extensions/index.md) | Extension methods for objects, strings, spans, and Unity types |
| [Tweening](tweening/index.md) | LitMotion conventions: `WithDefaults`, callbacks, motion handle lifetime |
| [UI](ui/index.md) | Fade and scale animation primitives, rect matching |
| [Utilities](utilities/index.md) | Random, caching, value containers, text, language codes, shortcuts, play mode, polyfills |
| [Editor](editor/index.md) | Editor resources, object templates, menu items, and drawers |
| [Tutorials](tutorials/index.md) | Cross-feature walkthroughs |

## Highlights

- **Failures as values** — [`ErrorOr<T>`](errors/error-or.md) makes expected failure part of
  the method signature; it is the standard return type for a service-layer method whose failure
  modes are expected, not exceptional.
- **Ref-counted asset loading** — the [asset manager](asset-management/index.md) deduplicates
  concurrent loads, tracks handle lifetimes, and disposes assets shortly after the last
  reference is released.
- **Ordered, generator-backed events** — [priority events](events/priority-events.md) invoke
  subscribers in a declared order, and the `[Subscribable]` source generator turns private
  event fields into typed public surfaces.
- **One tweening idiom** — [`WithDefaults`](tweening/index.md) is the motion preset behind
  every animation in Vecerdi.Extensions.UI.

## Meta

- [Documentation style guide](_style-guide.md) — conventions for writing these articles.
- [Companion files](assets/index.md) — copyable source files extracted from the articles.
- [Screenshot capture checklist](_capture-list.md) — every pending image placeholder with
  staging notes.
