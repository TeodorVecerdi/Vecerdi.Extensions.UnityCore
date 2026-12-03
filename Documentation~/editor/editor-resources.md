---
title: Editor resources
description: Finding editor-only assets in folders that carry the EditorResources label, by path or by name.
order: 2
tags: [editor]
sources:
  - Editor/EditorResources/EditorResources.cs
  - Editor/EditorResources/EditorResource.cs
  - Editor/Attributes/AngleAttributeDrawer.cs
---

# Editor resources

`EditorResources` loads assets that only editor code needs, such as icons and stylesheets for
drawers and editor windows. You put the assets in a folder that carries the `EditorResources`
asset label, and load them by their path inside that folder. The assets stay out of player
builds because they are not in a `Resources` folder, and the code keeps working when the labelled
folder is moved or renamed.

The types are in the `Vecerdi.Extensions.UnityCore.Editor` namespace.

```csharp
using UnityEngine;
using Vecerdi.Extensions.UnityCore.Editor;

// Assets/EditorAssets carries the label and holds Icons/Wrench.png.
var icon = EditorResources.Load<Texture2D>("Icons/Wrench");
```

## Labelling a folder

Select a folder in the Project window, open the asset labels control at the bottom of the
Inspector, and add the label `EditorResources`. Every asset in the folder, at any depth, can
then be loaded. The label's name is also available as the constant
`EditorResources.DirectoryLabel`.

<!-- CAPTURE: The Inspector for a selected Project-window folder (e.g. Assets/Graphics)
     with the asset label popup open, showing the EditorResources label applied
     to the folder. Crop to the bottom of the Inspector: the preview/label bar and the open
     label popup. -->
![Applying the EditorResources label to a folder](images/editor-resources-label.png)

A project can have any number of labelled folders, under `Assets` or inside a package. Every
lookup searches all of them.

> [!NOTE]
> The list of labelled folders is read once, when the editor loads its scripts. A folder you
> label or unlabel is picked up after the next domain reload, for example after a script
> compilation.

## Loading by path

`Load<T>` takes a path relative to a labelled folder, with forward slashes, and returns the
asset or `null`. `GetAssetPath<T>` takes the same path and returns the asset's project path
(`Assets/EditorAssets/Icons/Wrench.png`) or `null`.

- **With an extension** (`"Icons/Wrench.png"`), the file at that exact path is loaded.
- **Without an extension** (`"Icons/Wrench"`), the files named `Wrench` in the `Icons` folder
  are tried, whatever their extension, and the first one that loads as `T` is used.
- The asset has to load as `T`. A file at the right path that is of another type is not
  returned.
- When several labelled folders contain the path, the first match is used.

> [!WARNING]
> A file name that contains a dot, such as `Wrench.Large`, is read as a name with the extension
> `.Large`. Pass the full file name, `"Icons/Wrench.Large.png"`, for such a file.

A path that was found is remembered, so later calls with the same path do not search again. If
the asset at a remembered path no longer loads, the search runs again.

## Finding by name

`Find<T>` and `FindAll<T>` search the labelled folders for assets of type `T` by name, at any
depth:

```csharp
var icon = EditorResources.Find<Texture2D>("Wrench");
var icons = EditorResources.FindAll<Texture2D>("Wrench");
```

The search is `AssetDatabase.FindAssets` with the query as the name filter and `T` as the type
filter, so the query follows Unity's search rules for names. `Find` returns
the first result, or `null` when there is none. `FindAll` returns every result.

A query that contains a `/` is split at its last slash. The part after it is the name to search
for, and the part before it has to occur in the asset's path, ignoring case.
`Find<Texture2D>("Icons/Wrench")` returns a `Wrench` texture whose path contains `Icons`.

## Members

All four methods are static, are generic over `T : UnityEngine.Object`, and do not throw when
nothing matches.

| Member | Description |
|---|---|
| `Load<T>(string path)` | The asset at a path relative to a labelled folder, or `null` |
| `GetAssetPath<T>(string path)` | The project path of that asset, or `null` |
| `Find<T>(string query)` | The first asset of type `T` whose name matches the query, or `null` |
| `FindAll<T>(string query)` | Every asset of type `T` whose name matches the query. Empty when there is none |
| `DirectoryLabel` | The label's name, `"EditorResources"` |

## EditorResource&lt;T&gt;

An `EditorResource<T>` holds a path and loads the asset the first time its `Value` is read. Keep
one in a static field when a drawer or window uses the same asset every time it is built:

```csharp
using UnityEditor;
using UnityEngine.UIElements;
using Vecerdi.Extensions.UnityCore.Editor;

public sealed class ToolboxWindow : EditorWindow {
    private static readonly EditorResource<StyleSheet> s_StyleSheet = new("Toolbox/Toolbox");

    private void CreateGUI() {
        if (s_StyleSheet.Value is { } styleSheet) {
            rootVisualElement.styleSheets.Add(styleSheet);
        }
    }
}
```

| Member | Description |
|---|---|
| `EditorResource(string path)` | Stores the path. It is passed to `EditorResources.Load<T>` |
| `Value` | The asset, or `null` if it cannot be found |

`Value` keeps the asset after the first successful load. While the asset cannot be found,
`Value` is `null` and every read tries to load it again. If the loaded asset is later destroyed
or deleted, the next read loads it again.

The package uses this for its own assets. The [`[Angle]` drawer](drawers-and-inspectors.md)
loads its stylesheet from a labelled folder inside the package.

## See also

- [Drawers and inspectors](drawers-and-inspectors.md): the `[Angle]` and `OptionalValue<T>`
  drawers.
- [Menu items](menu-items.md): the commands the package adds to the editor's menus.
