---
title: Menu items
description: The commands the package adds to the editor's menu bar. Recompile scripts, open the persistent data folder, and reserialize the selected assets.
order: 3
tags: [editor]
sources:
  - Editor/MenuItems/CompilationMenuItems.cs
  - Editor/MenuItems/MiscMenuItems.cs
---

# Menu items

The package adds a `Vecerdi.Extensions` menu to the editor's menu bar, with three commands. They
need no setup.

| Command | What it does |
|---|---|
| Vecerdi.Extensions > Recompile Code | Requests a script compilation |
| Vecerdi.Extensions > Open Persistent Data Path | Shows `Application.persistentDataPath` in the file browser |
| Vecerdi.Extensions > Assets > Reserialize Selected Assets | Rewrites the selected assets in the current serialization format |

## Recompile Code

Requests a compilation of the project's scripts, as
`CompilationPipeline.RequestScriptCompilation()` does. Use it when the editor has not picked up
a change that needs one, such as an edited `csc.rsp` file or a replaced analyzer DLL.

When the editor runs in MSBuild compilation mode (started with `-enable-msbuild`), the command
requests the compilation through that mode's own entry point, so it works in both modes.

## Open Persistent Data Path

Opens the operating system's file browser at `Application.persistentDataPath`, the folder where
the project stores its saved data. The browser opens inside the folder, with the first entry
selected if there is one. The folder is created if it does not exist yet.

## Reserialize Selected Assets

Calls `AssetDatabase.ForceReserializeAssets` for the assets selected in the Project window.
Unity loads each asset and writes it and its `.meta` file back in the format of the running
editor version. Use it after a Unity upgrade to get the format changes of chosen assets into one
commit. The item is disabled while no asset is selected.

## See also

- [Editor resources](editor-resources.md): loading editor-only assets from labelled folders.
- [Drawers and inspectors](drawers-and-inspectors.md): the `[Angle]` and `OptionalValue<T>`
  drawers.
