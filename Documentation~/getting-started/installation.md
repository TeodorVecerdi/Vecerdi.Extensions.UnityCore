---
title: Installation
description: Installing through the Package Manager or as an embedded folder, the assemblies and how to reference them, and the dependency table.
order: 1
tags: [getting-started]
sources:
  - package.json
  - Package.Build.targets
  - Vecerdi.Extensions.Core/Vecerdi.Extensions.Core.csproj
  - Vecerdi.Extensions.Core/Annotations/JetBrainsAnnotations.cs
  - Vecerdi.Extensions.UnityCore/Vecerdi.Extensions.UnityCore.csproj
  - Vecerdi.Extensions.UnityCore/AssetManagement/Extensions/AssetManagementServiceCollectionExtensions.cs
  - Vecerdi.Extensions.UnityCore.Editor/Vecerdi.Extensions.UnityCore.Editor.csproj
  - Vecerdi.Extensions.UnityCore.Tests/Vecerdi.Extensions.UnityCore.Tests.csproj
---

# Installation

The package needs Unity 7, with scripts compiled by MSBuild, which is the default there. Version 0.2.0
is the last one for Unity 6000.7.

There are two ways to add it to a project: through the Package Manager, or embedded under `Assets/`.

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

Nothing else is needed, and the [`[Subscribable]` generator](../events/priority-events.md#the-subscribable-generator)
comes with the package. Scripts outside any assembly definition can use the package directly. For
code in an assembly of its own, see [Referencing the assemblies](#referencing-the-assemblies).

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
to develop the package alongside a project.

An embedded copy has no version number to choose. The project uses whatever is in the folder, and
you upgrade by updating the submodule or the copy.

UniTask has to be installed in the project, as described above.

An installed package tells Unity how your code reaches its projects, with the `Package.Build.targets` file in
its root. Unity does not look for that file under `Assets/`, so import it yourself. Create
`UnityProject.Build.targets` in the project's root folder, beside `Assets`, or add the line to the one
you have:

```xml
<Project>
    <Import Project="$(MSBuildThisFileDirectory)Assets/**/Package.Build.targets" />
</Project>
```

Assembly definitions and scripts outside any assembly definition can then use the package as described
under [Referencing the assemblies](#referencing-the-assemblies). A hand-written project references an
embedded copy by path, or by name with the lookup in
[Vecerdi.Extensions.Logging's README](https://github.com/TeodorVecerdi/Vecerdi.Extensions.Logging#embedded-under-assets).

## Assemblies

| Assembly | Folder | Contents |
|---|---|---|
| `Vecerdi.Extensions.Core` | `Vecerdi.Extensions.Core/` | The code that needs neither the engine nor UniTask: errors, events and `Notifiable<T>`, collections, caches, random numbers, text helpers, `AsyncHandler`, `DelayedCall`, `ThrottledCall` and the loggers |
| `Vecerdi.Extensions.UnityCore` | `Vecerdi.Extensions.UnityCore/` | Everything else: asset management, the UniTask helpers, Unity extensions and attributes |
| `Vecerdi.Extensions.UnityCore.Editor` | `Vecerdi.Extensions.UnityCore.Editor/` | Drawers, menu items and editor resources |
| `Vecerdi.Extensions.UnityCore.Tests` | `Vecerdi.Extensions.UnityCore.Tests/` | The package's tests |

The namespaces are `Vecerdi.Extensions.UnityCore.*` in both runtime assemblies, so a type's
`using` line does not depend on which assembly it is in.

`Vecerdi.Extensions.Core` also has the `JetBrains.Annotations` attributes that Unity does not ship, such
as `[StructuredMessageTemplate]` and `[ValueRange]`.

`Vecerdi.Extensions.Core` is an ordinary .NET 10 library, so a project outside Unity can use it too, through a
`<ProjectReference>` to a checkout.

## Referencing the assemblies

List the assemblies by name in an assembly definition:

```json
{
  "name": "MyGame",
  "references": ["Vecerdi.Extensions.UnityCore", "Vecerdi.Extensions.Core"]
}
```

In a hand-written project (`.csproj`), name the package's projects:

```xml
<ItemGroup>
    <UpmProjectReference Include="Vecerdi.Extensions.UnityCore.csproj" />
    <UpmProjectReference Include="Vecerdi.Extensions.Core.csproj" />
</ItemGroup>
```

An assembly definition has to list each assembly it uses, because Unity does not pass references on.
Reference `Vecerdi.Extensions.Core` alone from an assembly that must not reference the engine.

## Dependencies

| Dependency | Used for | How to get it |
|---|---|---|
| [UniTask](https://github.com/Cysharp/UniTask) | Async code throughout `Vecerdi.Extensions.UnityCore` | Install the git package `com.cysharp.unitask`, as described above |
| `Microsoft.Extensions.Logging.Abstractions`, `Microsoft.Extensions.DependencyInjection.Abstractions` | The loggers, and [asset management](../asset-management/README.md)'s logging and `AddAssetManager` | Nothing to do: Unity ships both with the editor. If your project has a `Directory.Packages.props` that manages versions centrally, list `Microsoft.Extensions.Logging.Abstractions` there |

## See also

- [Your first service](first-service.md): a walkthrough to follow once the package compiles.
