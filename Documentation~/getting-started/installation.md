---
title: Installation
description: How the package gets into a project as an embedded folder, its dependency table, and the compiler requirements it needs to build.
order: 1
tags: [getting-started]
sources:
  - Vecerdi.Extensions.UnityCore.asmdef
  - Editor/Vecerdi.Extensions.UnityCore.Editor.asmdef
  - Tests/Vecerdi.Extensions.UnityCore.Tests.asmdef
  - csc.rsp
  - Extensions/ObjectExtensions.cs
  - OptionalValue.cs
  - UI/MatchRectTransform.cs
  - Editor/ObjectTemplates/
  - Editor/Editors/FontAssetSaveDisabler.cs
  - AssetManagement/AssetManager.cs
  - AssetManagement/Extensions/AssetManagementServiceCollectionExtensions.cs
  - Attributes/JetBrainsAnnotations.cs
  - GlobalUsings.cs
---

# Installation

Vecerdi.Extensions.UnityCore is not published to any package registry and has no `package.json` —
it isn't a UPM package. It lives embedded in a project under `Assets/`, as a plain folder with
its own assembly definitions: `Vecerdi.Extensions.UnityCore.asmdef` for the runtime code, plus an
`Editor/` and a `Tests/` folder each with their own asmdef. In MediaVault, this folder is a git
submodule at `Assets/Scripts/Vecerdi.Extensions.UnityCore`. "Installing" the package means adding
this folder to a project — as a submodule, a subtree, or a plain copy — and satisfying the
dependencies below so the two asmdefs actually compile.

> [!NOTE]
> There is no installer, no menu item, and no version to pick from a registry. Whatever is
> checked into the folder is the version you get; upgrading means updating the submodule (or
> copy) to a newer commit.

## Dependencies

The runtime asmdef (`Vecerdi.Extensions.UnityCore.asmdef`) declares five assembly references.
Each needs a package present in the host project for the reference to resolve:

| Reference | Provided by | Found in this project |
|---|---|---|
| `LitMotion`, `LitMotion.Extensions` | [LitMotion](https://github.com/AnnulusGames/LitMotion) | UPM git package `com.annulusgames.lit-motion` in `Packages/manifest.json` |
| `UniTask` | [UniTask](https://github.com/Cysharp/UniTask) | UPM git package `com.cysharp.unitask` in `Packages/manifest.json` |
| `Unity.RenderPipelines.Core.Runtime` | Unity's Scriptable Render Pipeline core | Not listed directly in `manifest.json`; pulled in transitively as a dependency of `com.unity.render-pipelines.universal` (`17.2.0`), confirmed in `Packages/packages-lock.json` |
| `Unity.InputSystem` | Unity's Input System package | UPM registry package `com.unity.inputsystem` (`1.16.0`) in `Packages/manifest.json` |

The `Editor` asmdef additionally references `Unity.TextMeshPro` and `Unity.TextMeshPro.Editor`
(for [`FontAssetSaveDisabler`](../editor/drawers-and-inspectors.md)). Neither appears as its own
entry in `manifest.json` — in this project TextMeshPro ships merged into `com.unity.ugui`
(`2.0.0`), which is present. If your project's UGUI version predates that merge, you'll need
`com.unity.textmeshpro` installed separately.

Beyond the asmdef references, three more dependencies are load-bearing but invisible to the
asmdef reference list because they arrive as auto-referenced precompiled assemblies rather than
UPM packages with their own assembly definitions:

| Dependency | Used by | Provided by |
|---|---|---|
| Odin Inspector (`Sirenix.*`) | [`ObjectExtensions`](../extensions/object-extensions.md), `OptionalValue<T>`, [`MatchRectTransform`](../ui/match-rect-transform.md), [object templates](../editor/object-templates.md) | Precompiled DLLs (`Sirenix.Utilities.dll`, `Sirenix.OdinInspector.Editor.dll`, and others) under `Assets/External/Plugins/Sirenix/Assemblies/` — a third-party asset, not a UPM package |
| Microsoft.Extensions.DependencyInjection / Options / Configuration / Logging (abstractions) | [Asset management's](../asset-management/index.md) DI registration (`AssetManagementServiceCollectionExtensions`, `AssetManager`) | NuGet DLLs restored by NuGetForUnity under `Packages/nuget-packages/InstalledPackages/` (e.g. `Microsoft.Extensions.DependencyInjection.10.0.9/`, `Microsoft.Extensions.Options.10.0.9/`, `Microsoft.Extensions.Configuration.10.0.9/`, `Microsoft.Extensions.Logging.10.0.9/`) |
| `JetBrains.Annotations` | Nullability and usage attributes across the package | **Not an external dependency** — vendored directly inside the package at `Attributes/JetBrainsAnnotations.cs` |

> [!WARNING]
> Odin Inspector is a paid third-party asset. It is not bundled with the package and not
> resolvable through UPM — if your project doesn't already have it under `Assets/`, the classes
> that reference `Sirenix.Utilities`/`Sirenix.OdinInspector` will fail to compile.

## Compiler requirements

The package's `csc.rsp` doesn't set flags directly — it points at the repository's shared
response file:

```
@Assets/../Build/FirstParty.csc.rsp
```

which resolves to `-nullable:enable -warnaserror -langversion:preview -nowarn:0436`. The source
uses C# preview features that depend on this — extension members (`extension(...)` blocks) and
the `field` keyword appear throughout the package — so it will **not** compile against a vanilla
Unity C# setup. MediaVault runs a patched compiler configuration (see the repository's `Build/`
directory) to unlock these features on top of Unity's bundled Roslyn version; reproducing that
setup is a prerequisite for embedding this package in a project that doesn't already have it.
Don't expect to drop the folder into an unmodified Unity project and have it build.

## The companion analyzer package

`Vecerdi.Extensions.UnityCore.Analyzers` is a separate DLL — in MediaVault it lives at
`Assets/External/Libraries/Vecerdi.Extensions.UnityCore.Analyzers.1.5.0/`. It supplies the
`[Subscribable]` source generator that turns a private event field into a public property, plus
a Roslyn analyzer for LitMotion's `MotionHandle`. It is **not** optional for the package itself:
`Notifiable<T>` and `SimpleKeyboardShortcutsProvider` use `[Subscribable]` internally, and
`Notifiable<T>`'s `ValueChanged` interface member only exists through the generated property —
without the analyzer the package does not compile. Consuming assemblies that use
`[Subscribable]` in their own code need the analyzer applied to them as well; see the
[events area](../events/index.md) for the generator's contract.

## A note on usings

The package uses its own `GlobalUsings.cs` files (one for the runtime asmdef, one for `Editor/`)
internally to keep its own source terse. These have no effect outside the package — code you
write in your own project needs its own `using` directives for any `Vecerdi.Extensions.UnityCore.*`
namespace it touches, as shown in every sample throughout this documentation.

## See also

- [Your first service](first-service.md) — a guided walkthrough once the package is in your
  project and compiling.
