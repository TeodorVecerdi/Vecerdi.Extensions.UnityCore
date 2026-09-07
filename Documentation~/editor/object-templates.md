---
title: Object templates
description: GameObject > Vecerdi menu items that instantiate pre-configured prefab templates into the current hierarchy context.
order: 1
tags: [editor]
sources:
  - Editor/ObjectTemplates/
---

# Object templates

Object templates turn common UI building blocks — a label, an image, a scroll view, the button
variants used across Vecerdi.Extensions.UI — into one-click `GameObject > Vecerdi` menu items.
Each entry instantiates a configured prefab into the current hierarchy context instead of you
dragging one in from the Project window and re-parenting it by hand.

## Creating an object from a template

Right-click a `GameObject` in the Hierarchy (or use the `GameObject` menu with a selection
active) and open `GameObject > Vecerdi`. Picking an entry instantiates that template's prefab as
a child of the object you clicked; with nothing selected, it's added at the scene root. The new
object is renamed to a unique sibling name derived from the prefab's own name, selected in the
Hierarchy, and the whole operation — instantiate, unpack, reparent, reset transform — is one
undo step.

<!-- CAPTURE: The Hierarchy window right-click context menu open on a GameObject, with
     GameObject > Vecerdi expanded showing the template submenu entries (Label, Image,
     Vertical Scroll View, Horizontal Scroll View, Primary Button and its variants, Secondary
     Button and its variants, Ghost Button (icon), Link Button and its variant). Crop to the
     menu. -->
![The GameObject > Vecerdi template menu](images/object-templates-menu.png)

## The shipped template set

`EditorObjectTemplate` enumerates the template kinds; its `InspectorName` attributes give the
grouped labels shown both in the menu and in the templates asset's inspector:

| Template | Menu item |
|---|---|
| `Template_UI_Label` | Label |
| `Template_UI_Image` | Image |
| `Template_UI_ScrollView` | Vertical Scroll View |
| `Template_UI_HorizontalScrollView` | Horizontal Scroll View |
| `Template_UI_PrimaryButton` | Primary Button |
| `Template_UI_PrimaryButton_TextOnly` | Primary Button (text) |
| `Template_UI_PrimaryButton_IconOnly` | Primary Button (icon) — not currently wired to a menu item |
| `Template_UI_SecondaryButton` | Secondary Button |
| `Template_UI_SecondaryButton_TextOnly` | Secondary Button (text) |
| `Template_UI_SecondaryButton_IconOnly` | Secondary Button (icon) |
| `Template_UI_GhostButton_IconOnly` | Ghost Button (icon) |
| `Template_UI_LinkButton` | Link Button |
| `Template_UI_LinkButton_IconOnly` | Link Button (icon) |

Every kind is a valid key in the templates asset's dictionary (see below), but
`EditorObjectTemplateMenuItems` only registers a `GameObject` menu command for twelve of the
thirteen — `Template_UI_PrimaryButton_IconOnly` currently has no menu entry, so that slot can be
configured but not triggered from the menu.

## How instantiation behaves

Each menu item resolves its `EditorObjectTemplate` to an `EditorObjectTemplateConfig` from the
singleton templates asset and instantiates that config's prefab with
`PrefabUtility.InstantiatePrefab`. If the config's **Unpack Prefab** option is set, the instance
is immediately unpacked (`PrefabUtility.UnpackPrefabInstance`, outermost root) so it becomes a
plain hierarchy of GameObjects instead of a prefab instance — useful for templates you expect to
customize per-use rather than keep linked to their source prefab.

The whole sequence is wrapped in a single undo group: creation, the optional unpack, reparenting
under the clicked context object, and resetting the local transform (position to zero, rotation
to identity, scale copied from the prefab) all collapse into one `Ctrl+Z`. If no template is
found for the requested kind — the asset doesn't exist, or that key isn't configured — the menu
item logs an error and does nothing.

> [!NOTE]
> The internal `InstantiateTemplate` helper also accepts an optional post-configure callback for
> tweaking the new instance after creation, but none of the shipped menu items currently pass
> one — it exists purely as an extension point for future templates.

## Configuring templates

The template-to-prefab mapping lives in **EditorObjectTemplates**, an Odin
`SerializedScriptableObject` singleton with a dictionary keyed by `EditorObjectTemplate` and
valued by `EditorObjectTemplateConfig` (the prefab reference plus its **Unpack Prefab** toggle).
The class locates its own asset lazily through an
[`EditorResource<EditorObjectTemplates>`](editor-resources.md) pointed at
`"EditorObjectTemplates.asset"` — which means the asset must live inside a folder labeled
`EditorResources` somewhere in the project for it to be found at all. The package does not
ship one: templates are a per-project concept, so a project without the asset simply has no
working `GameObject/Vecerdi` menu items — each logs a warning naming the missing asset and
the label it expects, and nothing else happens. Create the asset through
**Assets > Create > Vecerdi > Editor Object Templates** inside a labeled folder to opt in.

To add or change a template, select the `EditorObjectTemplates.asset` instance, expand the
dictionary in its inspector, and assign a prefab (and unpacking preference) to the
`EditorObjectTemplate` key you want to configure.

<!-- CAPTURE: The Inspector for the EditorObjectTemplates.asset, with the templates dictionary
     expanded (DictionaryDrawerSettings ExpandedFoldout) showing a few configured entries —
     enum key, prefab reference, and the Unpack Prefab toggle. Crop to the Inspector panel. -->
![The EditorObjectTemplates asset inspector](images/object-templates-asset-inspector.png)

`EditorObjectTemplates` exposes three members for code that needs the same lookup the menu items
use:

| Member | Description |
|---|---|
| `Instance` | The singleton asset; throws `InvalidOperationException` if it isn't found in the project |
| `InstanceExists` | `true` when the asset is present, without throwing |
| `GetTemplate(EditorObjectTemplate)` | The configured `EditorObjectTemplateConfig` for a template kind, or `null` if unconfigured |

## See also

- [Editor resources](editor-resources.md) — how the labeled-folder asset lookup that locates
  `EditorObjectTemplates.asset` works, and how to use it for your own editor-only assets.
