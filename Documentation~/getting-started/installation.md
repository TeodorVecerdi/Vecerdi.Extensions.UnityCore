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
  - .gitignore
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
`Editor/` and a `Tests/` folder each with their own asmdef. A common setup embeds it as a git
submodule at a path like `Assets/Scripts/Vecerdi.Extensions.UnityCore`. "Installing" the package
means adding this folder to a project — as a submodule, a subtree, or a plain copy — and
satisfying the dependencies below so the two asmdefs actually compile.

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
| Microsoft.Extensions.DependencyInjection / Options / Configuration / Logging (abstractions) | [Asset management's](../asset-management/README.md) DI registration (`AssetManagementServiceCollectionExtensions`, `AssetManager`) | NuGet DLLs restored by NuGetForUnity under `Packages/nuget-packages/InstalledPackages/` (e.g. `Microsoft.Extensions.DependencyInjection.10.0.9/`, `Microsoft.Extensions.Options.10.0.9/`, `Microsoft.Extensions.Configuration.10.0.9/`, `Microsoft.Extensions.Logging.10.0.9/`) |
| `JetBrains.Annotations` | Nullability and usage attributes across the package | **Not an external dependency** — vendored directly inside the package at `Attributes/JetBrainsAnnotations.cs` |

> [!WARNING]
> Odin Inspector is a paid third-party asset. It is not bundled with the package and not
> resolvable through UPM — if your project doesn't already have it under `Assets/`, the classes
> that reference `Sirenix.Utilities`/`Sirenix.OdinInspector` will fail to compile.

## Compiler requirements

The source uses C# language features beyond what Unity accepts by default — extension members
(`extension(...)` blocks) and the `field` keyword appear throughout the package — so building it
needs two things: the compiling assemblies need `LangVersion` set to `preview` (or at least a
version that supports these features) with `Nullable` set to `enable`, and the Unity Editor's
own compiler needs to understand that language version at all.

**Setting the language version.** Unity auto-applies any `csc.rsp` file it finds in the same
folder as an assembly's `.asmdef`. This package has one, but it's git-ignored (see this folder's
`.gitignore`) because it just forwards to your project's own shared response file —
`-nullable:enable -warnaserror -langversion:preview -nowarn:0436` via
`@Assets/../Build/FirstParty.csc.rsp` — a convenience for that project, not something the
package ships to consumers. Embedding the package elsewhere means creating your own `csc.rsp`
next to `Vecerdi.Extensions.UnityCore.asmdef` (and the `Editor`/`Tests` asmdefs, or one
project-wide file at `Assets/csc.rsp`) containing at least:

```
-langversion:preview
-nullable:enable
```

> [!NOTE]
> `-warnaserror` and `-nowarn:0436` are this repository's own strictness choices, not
> requirements of the package — only the language version and nullable flags are load-bearing.

**Upgrading the Editor's compiler.** `LangVersion` alone isn't enough: Unity ships an older
Roslyn compiler that doesn't understand C# 14 syntax like extension members no matter what
`LangVersion` you request. Use
[UnityRoslynUpdater](https://github.com/DaZombieKiller/UnityRoslynUpdater) to replace the
Editor's compiler with one that actually supports it — this is a prerequisite for any project
using this package.

**Polyfilling the BCL.** Newer language features assume BCL APIs and compiler-required
attributes that Unity's older target framework doesn't ship. This project restores
[PolySharp](https://www.nuget.org/packages/PolySharp) via NuGetForUnity
(`Packages/nuget-packages/InstalledPackages/PolySharp.1.16.0/`) to backfill most of them; the
package's own [polyfills](../utilities/polyfills-and-hacks.md) cover what PolySharp doesn't.

## The companion analyzer package

`Vecerdi.Extensions.UnityCore.Analyzers` is a separate DLL — a project vendoring it might place
it at a path like `Assets/External/Libraries/Vecerdi.Extensions.UnityCore.Analyzers.1.5.0/`. It
supplies the `[Subscribable]` source generator that turns a private event field into a public property, plus
a Roslyn analyzer for LitMotion's `MotionHandle`. It is **not** optional for the package itself:
`Notifiable<T>` and `SimpleKeyboardShortcutsProvider` use `[Subscribable]` internally, and
`Notifiable<T>`'s `ValueChanged` interface member only exists through the generated property —
without the analyzer the package does not compile. Consuming assemblies that use
`[Subscribable]` in their own code need the analyzer applied to them as well; see the
[events area](../events/README.md) for the generator's contract.

## A note on usings

The package uses its own `GlobalUsings.cs` files (one for the runtime asmdef, one for `Editor/`)
internally to keep its own source terse. These have no effect outside the package — code you
write in your own project needs its own `using` directives for any `Vecerdi.Extensions.UnityCore.*`
namespace it touches, as shown in every sample throughout this documentation.

## See also

- [Your first service](first-service.md) — a guided walkthrough once the package is in your
  project and compiling.
