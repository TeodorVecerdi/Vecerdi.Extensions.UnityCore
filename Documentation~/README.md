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
[Getting Started](getting-started/README.md).

## Areas

| Area | What lives there |
|---|---|
| [Getting started](getting-started/README.md) | Installation, dependencies, and a tour of the package's layers |
| [Errors](errors/README.md) | `ErrorOr<T>` results and the `Error` record — failures as values |
| [Asset management](asset-management/README.md) | The ref-counted async asset manager: handles, keys, loaders |
| [Async](async/README.md) | Cancellation scopes, delayed and throttled calls, awaited-LINQ helpers |
| [Events](events/README.md) | Priority-ordered events, `Notifiable<T>` change notification, the `[Subscribable]` generator |
| [Collections](collections/README.md) | `CircularBuffer<T>`, `ChunkedList<T>`, and collection helpers |
| [Extensions](extensions/README.md) | Extension methods for objects, strings, spans, and Unity types |
| [Tweening](tweening/README.md) | LitMotion conventions: `WithDefaults`, callbacks, motion handle lifetime |
| [UI](ui/README.md) | Fade and scale animation primitives, rect matching |
| [Utilities](utilities/README.md) | Random, caching, value containers, text, language codes, shortcuts, play mode, polyfills, Unity paths |
| [Editor](editor/README.md) | Editor resources, object templates, menu items, and drawers |
| [Tutorials](tutorials/README.md) | Cross-feature walkthroughs |

## Highlights

- **Failures as values** — [`ErrorOr<T>`](errors/error-or.md) makes expected failure part of
  the method signature; it is the standard return type for a service-layer method whose failure
  modes are expected, not exceptional.
- **Ref-counted asset loading** — the [asset manager](asset-management/README.md) deduplicates
  concurrent loads, tracks handle lifetimes, and disposes assets shortly after the last
  reference is released.
- **Ordered, generator-backed events** — [priority events](events/priority-events.md) invoke
  subscribers in a declared order, and the `[Subscribable]` source generator turns private
  event fields into typed public surfaces.
- **One tweening idiom** — [`WithDefaults`](tweening/README.md) is the motion preset behind
  every animation in Vecerdi.Extensions.UI.

## Meta

- [Documentation style guide](_style-guide.md) — conventions for writing these articles.
- [Companion files](assets/README.md) — copyable source files extracted from the articles.
- [Screenshot capture checklist](_capture-list.md) — every pending image placeholder with
  staging notes.
