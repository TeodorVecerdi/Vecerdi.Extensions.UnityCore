---
title: Editor
description: Editor-only tooling -- labeled editor resource discovery, menu items, and custom drawers.
order: 0
tags: [index, editor]
---

# Editor

The editor area covers tooling that lives in the `Vecerdi.Extensions.UnityCore.Editor` assembly:
editor-only code that never ships in a player build. Where the rest of the package is mostly
runtime API you call from your own scripts, everything here is a Unity Editor extension —
menu items, custom property drawers, a custom Inspector, and a small asset-discovery system that
the other two lean on.

One piece is foundational: [editor resources](editor-resources.md), a label-based system for
finding editor-only assets (icons, stylesheets, configuration singletons) without a hardcoded
path. The remaining articles, [menu items](menu-items.md) and
[drawers and inspectors](drawers-and-inspectors.md), cover standalone tools: project-wide menu
commands and a couple of custom Inspector experiences.

## Articles

| Article | What it covers |
|---|---|
| [Editor resources](editor-resources.md) | Label-based discovery of editor-only assets; `EditorResources`, `EditorResource<T>` |
| [Menu items](menu-items.md) | `Vecerdi.Extensions` and `Assets` menu commands, and the `CompilationConfiguration` asset |
| [Drawers and inspectors](drawers-and-inspectors.md) | The `[Angle]` property drawer |

## Types at a glance

| Type | Documented in |
|---|---|
| `EditorResources`, `EditorResource<T>` | [Editor resources](editor-resources.md) |
| `CompilationConfiguration` | [Menu items](menu-items.md) |
| `AngleAttribute`, `AngleAttributeDrawer` | [Drawers and inspectors](drawers-and-inspectors.md) |
