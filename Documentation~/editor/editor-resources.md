---
title: Editor resources
description: Label-based discovery of editor-only assets -- folders labeled EditorResources are indexed at load and queried by path or name.
order: 2
tags: [editor]
sources:
  - Editor/EditorResources/
---

# Editor resources

`EditorResources` is the package's answer to "where do editor-only assets live?" without the
usual trade-offs: no `Resources/` folder that ships assets into the build, no hardcoded project
path that breaks the moment a folder moves. Instead, you put the asset anywhere under a folder
carrying the `EditorResources` asset label, and editor code looks it up by a path relative to
that folder — or just by name. The package's own tooling eats this dog food: the
[`[Angle]` drawer](drawers-and-inspectors.md) loads its knob textures through it, and the
[object templates](object-templates.md) singleton locates its `EditorObjectTemplates.asset`
the same way.

## Labeling a folder

Select a folder in the Project window and open the label picker at the bottom-right of the
Inspector (the blue label icon on the preview bar). Type `EditorResources` and confirm — the
label appears on the folder, and everything inside it (at any depth) becomes discoverable.

<!-- CAPTURE: The Inspector for a selected Project-window folder (e.g. Assets/Graphics in
     MediaVault) with the asset label popup open, showing the EditorResources label applied
     to the folder. Crop to the bottom of the Inspector: the preview/label bar and the open
     label popup. -->
![Applying the EditorResources label to a folder](images/editor-resources-label.png)

A project can have any number of labeled folders; lookups search all of them. MediaVault, for
example, labels `Assets/Graphics` (which holds `EditorIcons/`) alongside a root
`Assets/EditorResources` folder.

> [!NOTE]
> The labeled-folder set is captured once, in an `[InitializeOnLoad]` static constructor. A
> folder you label (or unlabel) is picked up at the next domain reload — a script recompile or
> editor restart — not immediately. The full-path resolution also assumes labeled folders live
> under `Assets/`; folders inside `Packages/` are not supported.

## Loading by path

`GetAssetPath<T>` and `Load<T>` resolve a path *relative to the labeled folders*. With
`Assets/Graphics` labeled, the drawer's texture at
`Assets/Graphics/EditorIcons/AngleAttribute/AngleBackground.png` loads as:

```csharp
using UnityEngine;
using Vecerdi.Extensions.UnityCore.Editor;

var texture = EditorResources.Load<Texture2D>("EditorIcons/AngleAttribute/AngleBackground");
```

The extension is optional. With an extension, each labeled folder is probed directly for the
exact relative path. Without one, the target directory is enumerated for any file matching the
name (skipping `.meta` files), so you don't have to care whether an icon is a `.png` or a
`.tga`. Either way the asset must load as `T`, so the type parameter doubles as a filter.

Successful resolutions are cached in an in-memory index for the rest of the domain lifetime.
The cache self-heals: if a cached asset has since been deleted, the entry is dropped and the
search runs again.

## Finding by name

`Find<T>` and `FindAll<T>` skip paths entirely and run an `AssetDatabase` search scoped to the
labeled folders — the query is an asset name combined with a `t:` type filter:

```csharp
var icon = EditorResources.Find<Texture2D>("AngleBackground");
var allIcons = EditorResources.FindAll<Texture2D>("Angle");
```

A query containing a `/` is treated as a path-qualified name: the last segment is the name to
search for, and the rest must appear (case-insensitively) in the match's path relative to a
labeled folder — `Find<Texture2D>("AngleAttribute/AngleBackground")` matches the icon above but
not a same-named texture elsewhere. `Find` returns the first match; `FindAll` returns them all.

## The API at a glance

All four lookups are `[MustUseReturnValue]` and return `null` (or an empty sequence) when
nothing matches — a missing editor asset is an expected condition, not an exception.

| Member | Description |
|---|---|
| `GetAssetPath<T>(string path)` | The project-relative asset path for a labeled-folder-relative path, or `null` |
| `Load<T>(string path)` | The asset at a labeled-folder-relative path, or `null` |
| `Find<T>(string query)` | The first asset matching a name (optionally path-qualified) query, or `null` |
| `FindAll<T>(string query)` | Every asset matching the query |

## The lazy wrapper

Most consumers don't call `Load` repeatedly — they declare an `EditorResource<T>` field once and
read its `Value`:

```csharp
using UnityEngine;
using Vecerdi.Extensions.UnityCore.Editor;

private static readonly EditorResource<Texture2D> s_KnobTexture =
    new("EditorIcons/AngleAttribute/AngleBackground");

// Later, e.g. inside OnGUI:
GUI.DrawTexture(rect, s_KnobTexture.Value!, ScaleMode.ScaleToFit);
```

`Value` loads on first access and caches the result. The cache is destroyed-object aware: it
checks the stored reference through the package's Unity-null-safe `OrNull` helper, so an asset
that has been unloaded or deleted reads as `null` and triggers a fresh `Load` on the next
access instead of handing you a stale "fake null" object. `Value` stays `null` for as long as
the asset genuinely cannot be found.

Reach for this system whenever editor code needs an asset that should not ship in the build:
custom drawer icons, editor window art, or editor configuration singletons like
`EditorObjectTemplates.asset`.

## See also

- [Object templates](object-templates.md) — the `EditorObjectTemplates` singleton resolved via
  `EditorResource<T>`.
- [Drawers and inspectors](drawers-and-inspectors.md) — the `[Angle]` drawer, whose knob
  textures load through this system.
