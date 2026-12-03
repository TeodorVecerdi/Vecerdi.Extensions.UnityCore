---
title: Installation
description: Installing through the Package Manager or as an embedded folder, the dependency table, and the compiler requirements on Unity 6.
order: 1
tags: [getting-started]
sources:
  - package.json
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

There are two ways to get the package into a project: through the Package Manager, on Unity 7,
or embedded under `Assets/`, which also works on Unity 6000.7 with the compiler setup described
under [Compiler requirements](#compiler-requirements).

## Through the Package Manager

The package id is `ai.vecerdi.extensions.unity-core`, and its manifest asks for Unity 7000.0.

1. **Install UniTask first.** The package needs it, and it is not installed for you: a package
   manifest can only depend on packages from a registry, and UniTask is installed from git. In
   **Window > Package Manager**, choose **+ > Install package from git URL** and enter
   `https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask`.
2. **Install the package** the same way, with
   `https://github.com/TeodorVecerdi/Vecerdi.Extensions.UnityCore.git`.

Or add both to `Packages/manifest.json`:

```json
{
  "dependencies": {
    "com.cysharp.unitask": "https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask",
    "ai.vecerdi.extensions.unity-core": "https://github.com/TeodorVecerdi/Vecerdi.Extensions.UnityCore.git"
  }
}
```

Nothing else is needed on Unity 7: the editor compiles the package with the language version it
needs, and the [bundled analyzer](#the-bundled-analyzer) comes with it. Code in a project without
assembly definitions can use the package directly; an assembly definition of yours references
`Vecerdi.Extensions.UnityCore`, `Vecerdi.Extensions.Core`, or both (see below).

To run the package's own tests, add the test framework (`com.unity.test-framework`) and list the
package under `testables` in the same file:

```json
{
  "testables": ["ai.vecerdi.extensions.unity-core"]
}
```

## Embedded under Assets

The package also works as a plain folder under `Assets/`, with its own assembly definitions:
`Vecerdi.Extensions.UnityCore.asmdef` for the runtime code, a `Core/` folder with
`Vecerdi.Extensions.Core.asmdef` for the part of it that needs nothing from the engine, plus an
`Editor/` and a `Tests/` folder each with their own asmdef. A common setup embeds it as a git
submodule at a path like `Assets/Scripts/Vecerdi.Extensions.UnityCore`. The folder can be a
submodule, a subtree, or a plain copy; either way the dependencies below have to be there for the
asmdefs to compile. This is the route for developing the package alongside a project, and the only
one on Unity 6000.7.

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
> An embedded copy has no version to pick: whatever is checked into the folder is the version you
> get, and upgrading means updating the submodule (or copy) to a newer commit.

## Dependencies

The runtime asmdef (`Vecerdi.Extensions.UnityCore.asmdef`) declares one assembly reference.
It needs a package present in the project to resolve:

| Reference | Provided by | Installed as |
|---|---|---|
| `UniTask` | [UniTask](https://github.com/Cysharp/UniTask) | The git package `com.cysharp.unitask`, added to `Packages/manifest.json` |

Beyond that reference, the assemblies use two more things. Neither is a package, and neither
needs anything from the host project:

| Dependency | Used by | Provided by |
|---|---|---|
| `Microsoft.Extensions.Logging.Abstractions` / `Microsoft.Extensions.DependencyInjection.Abstractions` | [Asset management](../asset-management/README.md): `AssetManager`'s logging and the `AddAssetManager` registration | **Not an external dependency** — Unity ships both with the editor (`BCLExtensions`, 6000.6 and later) and the asmdefs name the two DLLs; no NuGet package is needed |
| `JetBrains.Annotations` | Nullability and usage attributes across the package | **Not an external dependency** — vendored directly inside the package at `Core/Polyfills/JetBrainsAnnotations.cs` |

> [!NOTE]
> Odin Inspector is not required. A project that has it gets one accommodation: the package's
> UI Toolkit drawers sit correctly inside Odin's inspector (see
> [Drawers and inspectors](../editor/drawers-and-inspectors.md)).

## Compiler requirements

This section is for Unity 6000.7, where the package can only be embedded. Unity 7 compiles with
the latest C# version on .NET 10, so none of it applies there.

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
