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

There are two ways to add the package to a project:

- Through the Package Manager. This needs Unity 7.
- Embedded under `Assets/`. This also works on Unity 6000.7, with the setup described under
  [Compiler requirements](#compiler-requirements).

## Through the Package Manager

1. **Install UniTask first** as the package needs it. In **Window > Package Manager**, choose
   **+ > Install package from git URL** and enter `https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask`.
2. **Install the package** the same way, with `https://github.com/TeodorVecerdi/Vecerdi.Extensions.UnityCore.git`.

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
needs, and the [`[Subscribable]` generator](../events/priority-events.md#the-subscribable-generator)
comes with it. Code in a project without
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

The package also works as a folder under `Assets/`, for example as a git submodule at
`Assets/Scripts/Vecerdi.Extensions.UnityCore`. A subtree or a plain copy works too. Use this route
to develop the package alongside a project, or to use it on Unity 6000.7.

An embedded copy has no version number to choose. The project uses whatever is in the folder, and
you upgrade by updating the submodule or the copy.

UniTask has to be installed in the project, as described above. On Unity 6000.7 the
[compiler requirements](#compiler-requirements) apply as well.

## Assemblies

| Assembly | Folder | Contents |
|---|---|---|
| `Vecerdi.Extensions.Core` | `Core/` | The code that needs neither the engine nor UniTask: errors, events and `Notifiable<T>`, collections, caches, random numbers, polyfills, text helpers, `AsyncHandler`, `DelayedCall`, `ThrottledCall` and the loggers |
| `Vecerdi.Extensions.UnityCore` | the package root | Everything else: asset management, the UniTask helpers, Unity extensions and attributes |
| `Vecerdi.Extensions.UnityCore.Editor` | `Editor/` | Drawers, menu items and editor resources |
| `Vecerdi.Extensions.UnityCore.Tests` | `Tests/` | The package's tests |

The namespaces are `Vecerdi.Extensions.UnityCore.*` in both runtime assemblies, so a type's
`using` line does not depend on which assembly it is in.

An assembly definition of yours has to reference each assembly it uses, because Unity does not
pass references on. Reference `Vecerdi.Extensions.Core` alone from an assembly that must not
reference the engine. Reference both for code that uses types from both.

## Dependencies

| Dependency | Used for | How to get it |
|---|---|---|
| [UniTask](https://github.com/Cysharp/UniTask) | Async code throughout `Vecerdi.Extensions.UnityCore` | Install the git package `com.cysharp.unitask`, as described above |
| `Microsoft.Extensions.Logging.Abstractions`, `Microsoft.Extensions.DependencyInjection.Abstractions` | The loggers, and [asset management](../asset-management/README.md)'s logging and `AddAssetManager` | Nothing to do. Unity ships both with the editor |

## Compiler requirements

This section applies to Unity 6000.7 only. Unity 7 compiles the package with a C# version and
runtime that have everything it needs.

The package uses C# features that Unity 6000.7 does not support by default, such as extension
members and the `field` keyword. Three things are needed to compile it there:

1. **A newer compiler.** The compiler that ships with Unity 6000.7 does not know this syntax. Use
   [UnityRoslynUpdater](https://github.com/DaZombieKiller/UnityRoslynUpdater) to replace the
   editor's compiler.
2. **Compiler options for each assembly.** Unity reads a `csc.rsp` file from the folder of an
   assembly definition. Create one next to each of the package's four `.asmdef` files, with at
   least:

   ```
   -langversion:preview
   -nullable:enable
   ```

   The package's `.gitignore` ignores these files, so they stay local to your project.
3. **Polyfills.** The newer language features need types that Unity 6000.7's runtime does not
   have. [PolySharp](https://www.nuget.org/packages/PolySharp) provides most of them, and the
   package's own [polyfills](../utilities/polyfills.md) cover the rest.

## See also

- [Your first service](first-service.md): a walkthrough to follow once the package compiles.
