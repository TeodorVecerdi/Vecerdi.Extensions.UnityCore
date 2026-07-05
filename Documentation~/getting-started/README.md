---
title: Getting started
description: How the package gets into a project, what it depends on, and a guided walkthrough tying its core layers together.
order: 0
tags: [index, getting-started]
---

# Getting started

This area is the on-ramp: how the package physically gets into a project, what else has to be
present for it to compile, and one guided example that touches several areas at once so the
pieces click together before you go read them in isolation. Everything else in this
documentation is a reference for a specific area; this is the only place that talks about the
package as a whole.

If you already have the package in your project and just want to know where to read next, the
paths below route by what you're building:

- **Service-layer authors** — writing methods that can fail and need to be awaited safely — read
  [Errors](../errors/README.md) first, then [Async](../async/README.md) for cancelling stale work
  when a caller re-triggers it.
- **UI builders** — animating panels, buttons, or anything else that fades or scales — read
  [Tweening](../tweening/README.md) for the shared motion conventions, then
  [UI](../ui/README.md) for the `IFadeable`/`IScaleable` contracts built on top of them.
- **Editor tooling users** — configuring object templates, menu items, or custom drawers — read
  [Editor](../editor/README.md) directly; it doesn't depend on the runtime areas above.

Everyone else can start with the [installation](installation.md) article and skim the root
[README](../README.md) for the full area map.

## Articles

| Article | What it covers |
|---|---|
| [Installation](installation.md) | Adding the package as an embedded folder, its dependency table, and compiler requirements |
| [Your first service](first-service.md) | A guided walkthrough combining a result-returning service, a cancellation scope, a notifiable value, and a fading panel |

Once the pieces here click, the [tutorials](../tutorials/README.md) go further: each one builds a
complete game feature — a HUD, an ability bar, a loot system, a turn-order pipeline — or a
desktop-tool search field, end to end.
