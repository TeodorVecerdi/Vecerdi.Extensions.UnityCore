---
title: Menu items
description: The package's editor menu commands -- recompile, persistent data path, asset reserialization, and assembly definition configuration.
order: 3
tags: [editor]
sources:
  - Editor/MenuItems/
---

# Menu items

The package adds a handful of menu commands to the editor: two general conveniences under a
top-level `Vecerdi.Extensions` menu, an asset maintenance command, and a compilation setup
workflow built around the `CompilationConfiguration` asset. None of them require setup — they
appear as soon as the package is in the project.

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

## Configure Assembly Definition(s)

**Assets > Scripting > Configure Assembly Definition(s)** appears in the Project window's
context menu when at least one `.asmdef` asset is selected (the command validates the
selection; with no assembly definition selected it is disabled). For each selected assembly
definition, it copies one of the host repository's compiler response files next to the
`.asmdef`:

- `Build/FirstParty/csc.rsp` for first-party assemblies,
- `Build/ThirdParty/csc.rsp` for everything else,

overwriting any existing `csc.rsp` in that folder, then refreshes the asset database.

Unity passes a `csc.rsp` sitting next to an assembly definition to the C# compiler when
building that assembly, so this is how an assembly opts into the repository's compiler flags —
language version, extra defines, analyzer settings — without editing per-assembly settings by
hand. The two source files are expected at `Build/FirstParty/csc.rsp` and
`Build/ThirdParty/csc.rsp` two levels above `Assets/` (the host repository's layout); if the
required file is missing, the command logs an error for that assembly and skips it.

## CompilationConfiguration

Whether an assembly counts as first-party is decided by a `CompilationConfiguration` asset.
Create one via **Assets > Create > Vecerdi.Extensions > Compilation Configuration**; its single
setting is the list of first-party name prefixes:

| Field | Default | Description |
|---|---|---|
| `First Party Prefixes` | `["Vecerdi."]` | Assembly name prefixes treated as first-party |

The asset also exposes the check in code — `IsFirstPartyAssembly(string)` returns `true` when
the assembly name starts with any configured prefix.

When **Configure Assembly Definition(s)** runs, it searches the project for a
`CompilationConfiguration` asset and uses the first one found; with more than one config asset
in the project the choice is unspecified, and the lookup result is cached for the rest of the
editor session. Without any config asset, the command falls back to the built-in default:
assemblies whose name starts with `Vecerdi.` are first-party.

## See also

- [Editor resources](editor-resources.md) — the label-based asset lookup used by the package's
  other editor tooling.
