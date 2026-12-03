---
title: Menu items
description: The package's editor menu commands -- recompile, persistent data path, and asset reserialization.
order: 3
tags: [editor]
sources:
  - Editor/MenuItems/
---

# Menu items

The package adds a handful of menu commands to the editor: two general conveniences under a
top-level `Vecerdi.Extensions` menu and an asset maintenance command. None of them require
setup — they appear as soon as the package is in the project.

## Recompile Code

**Vecerdi.Extensions > Recompile Code** calls `CompilationPipeline.RequestScriptCompilation()`,
forcing a full script compilation pass. Use it when the editor hasn't picked up a change that
should have triggered one — an edited `csc.rsp`, a source generator update, or a stale compile
state after switching branches.

## Open Persistent Data Path

**Vecerdi.Extensions > Open Persistent Data Path** reveals `Application.persistentDataPath` in
the operating system's file browser — the folder where the application stores its saved data,
which is otherwise tedious to navigate to by hand. If the folder has any contents, the first
entry is highlighted so the browser opens *inside* the folder rather than merely selecting it.

## Reserialize Selected Assets

**Vecerdi.Extensions > Assets > Reserialize Selected Assets** runs
`AssetDatabase.ForceReserializeAssets` over the assets currently selected in the Project
window, rewriting their serialized files (and `.meta` files) in the current Unity version's
format. Reach for it when upgrading Unity leaves assets in a mixed serialization state, or when
you want a one-time noisy diff instead of assets re-serializing piecemeal as they get touched.

## See also

- [Editor resources](editor-resources.md) — the label-based asset lookup used by the package's
  other editor tooling.
