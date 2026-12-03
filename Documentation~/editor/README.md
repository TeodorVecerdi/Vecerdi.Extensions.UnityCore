---
title: Editor
description: Editor-only tools of the package. Labelled resource folders, menu commands, property drawers, and the bundled Roslyn analyzer.
order: 0
tags: [index, editor]
---

# Editor

This area covers the parts of the package that run only in the Unity Editor. Most of it is in the
`Vecerdi.Extensions.UnityCore.Editor` assembly, which is not included in player builds:

- [Editor resources](editor-resources.md) finds editor-only assets in folders that carry the
  `EditorResources` label, so editor code does not hard-code project paths.
- [Menu items](menu-items.md) lists the commands the package adds to the editor's menu bar.
- [Drawers and inspectors](drawers-and-inspectors.md) describes the property drawers for
  `[Angle]` and `OptionalValue<T>`, and a helper for writing your own UI Toolkit drawers.

The package also bundles a Roslyn analyzer, which runs when your scripts are compiled.
[Analyzers](analyzers.md) lists its diagnostics and suppressions.

## Articles

| Article | What it covers |
|---|---|
| [Editor resources](editor-resources.md) | Labelling a folder, loading an asset by path, finding assets by name, and `EditorResource<T>` |
| [Menu items](menu-items.md) | Recompile Code, Open Persistent Data Path, and Reserialize Selected Assets |
| [Drawers and inspectors](drawers-and-inspectors.md) | The `[Angle]` knob, the `OptionalValue<T>` drawer, and `UIToolkitDrawerCompat` |
| [Analyzers](analyzers.md) | The diagnostics `VUC0001` to `VUC0014`: what is reported and what is suppressed |

## Types at a glance

| Type | Documented in |
|---|---|
| `EditorResources`, `EditorResource<T>` | [Editor resources](editor-resources.md) |
| `AngleAttribute`, `AngleAttributeDrawer` | [Drawers and inspectors](drawers-and-inspectors.md) |
| `OptionalValueDrawer`, `UIToolkitDrawerCompat` | [Drawers and inspectors](drawers-and-inspectors.md) |
