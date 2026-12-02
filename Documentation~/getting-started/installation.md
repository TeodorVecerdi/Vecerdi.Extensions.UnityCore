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
  - AssetManagement/AssetManager.cs
  - AssetManagement/Extensions/AssetManagementServiceCollectionExtensions.cs
  - Core/Polyfills/JetBrainsAnnotations.cs
  - GlobalUsings.cs
  - Core/Vecerdi.Extensions.Core.asmdef
---

# Installation

Vecerdi.Extensions.UnityCore is not published to any package registry and has no `package.json` —
it isn't a UPM package. It lives embedded in a project under `Assets/`, as a plain folder with
its own assembly definitions: `Vecerdi.Extensions.UnityCore.asmdef` for the runtime code, a
`Core/` folder with `Vecerdi.Extensions.Core.asmdef` for the part of it that needs nothing from
the engine, plus an `Editor/` and a `Tests/` folder each with their own asmdef. A common setup embeds it as a git
submodule at a path like `Assets/Scripts/Vecerdi.Extensions.UnityCore`. "Installing" the package
means adding this folder to a project — as a submodule, a subtree, or a plain copy — and
satisfying the dependencies below so the asmdefs actually compile.

## Two runtime assemblies

The runtime code is split in two by what it may reference:

| Assembly | Folder | Holds |
|---|---|---|
| `Vecerdi.Extensions.Core` | `Core/` | Everything that needs neither the engine nor UniTask: the error types, events and `Notifiable<T>`, collections, caches, random, the polyfills, text and string helpers, `AsyncHandler` with `DelayedCall` and `ThrottledCall`, the static loggers. It sets `noEngineReferences`. |
| `Vecerdi.Extensions.UnityCore` | the package root | Everything else: asset management, the `UniTask` helpers, Unity extensions and attributes. It references Core. |

The split is about what an assembly can build against, not about what the code is: the
namespaces are `Vecerdi.Extensions.UnityCore.*` in both, so a type keeps its `using` whichever
side it is on. An assembly of yours that must not reference the engine references
`Vecerdi.Extensions.Core` alone; one that uses types from both references both, since Unity does
not pass a reference on to the assemblies that depend on it.

> [!NOTE]
> There is no installer, no menu item, and no version to pick from a registry. Whatever is
> checked into the folder is the version you get; upgrading means updating the submodule (or
> copy) to a newer commit.

## Dependencies

The runtime asmdef (`Vecerdi.Extensions.UnityCore.asmdef`) declares one assembly reference.
It needs a package present in the host project to resolve:

| Reference | Provided by | Found in this project |
|---|---|---|
| `UniTask` | [UniTask](https://github.com/Cysharp/UniTask) | UPM git package `com.cysharp.unitask` in `Packages/manifest.json` |

Beyond the asmdef references, three more dependencies are load-bearing but invisible to the
asmdef reference list because they arrive as auto-referenced precompiled assemblies (or engine
assemblies, or vendored source) rather than UPM packages with their own assembly definitions:

| Dependency | Used by | Provided by |
|---|---|---|
| Odin Inspector (`Sirenix.*`) | [`ObjectExtensions`](../extensions/object-extensions.md), `OptionalValue<T>` | Precompiled DLLs (`Sirenix.Utilities.dll`, `Sirenix.OdinInspector.Editor.dll`, and others) under `Assets/External/Plugins/Sirenix/Assemblies/` — a third-party asset, not a UPM package |
| `Microsoft.Extensions.Logging.Abstractions` / `Microsoft.Extensions.DependencyInjection.Abstractions` | [Asset management](../asset-management/README.md): `AssetManager`'s logging and the `AddAssetManager` registration | **Not an external dependency** — Unity ships both with the editor (`BCLExtensions`, 6000.6 and later) and references them in every assembly; no NuGet package is needed |
| `JetBrains.Annotations` | Nullability and usage attributes across the package | **Not an external dependency** — vendored directly inside the package at `Core/Polyfills/JetBrainsAnnotations.cs` |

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
package's own [polyfills](../utilities/polyfills.md) cover what PolySharp doesn't.

## The bundled analyzer

`Vecerdi.Extensions.UnityCore.Analyzers` ships inside the package: the DLL lives in `Analyzers/`
(labeled `RoslynAnalyzer` in its `.meta`) and its source, tests and solution in `Analyzers~/`, which
Unity ignores. A Release build of the analyzer project republishes the DLL into `Analyzers/`. It
supplies the `[Subscribable]` source generator that turns a private event field into a public property, plus
a code fix that makes a class using it `partial`. Because the DLL sits under the package's
asmdef, Unity applies it to UnityCore and to every assembly that references UnityCore, so
consumers using `[Subscribable]` get it with no setup; `SubscribableAttribute` itself is a regular
public type in the package.

Unity does not apply it to the Core assembly, which sits in its own asmdef and does not reference
UnityCore. Nothing in Core relies on it: `Notifiable<T>` writes its `ValueChanged` property out by
hand. The same goes for an assembly of yours that references only `Vecerdi.Extensions.Core` — the
attribute compiles there, but no property is generated. See the [events area](../events/README.md) for the generator's contract.

## A note on usings

The package uses its own `GlobalUsings.cs` files (one for the runtime asmdef, one for `Editor/`)
internally to keep its own source terse. These have no effect outside the package — code you
write in your own project needs its own `using` directives for any `Vecerdi.Extensions.UnityCore.*`
namespace it touches, as shown in every sample throughout this documentation.

## See also

- [Your first service](first-service.md) — a guided walkthrough once the package is in your
  project and compiling.
