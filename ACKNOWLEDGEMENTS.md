# Acknowledgements

This library builds on the work of others. This document lists third-party material
incorporated into the repository and the external projects the library depends on or
integrates with. License names below are summaries — each upstream project's own license
text is authoritative.

## Incorporated third-party material

| Material | Where | Origin | License |
|---|---|---|---|
| JetBrains.Annotations attribute declarations | `Attributes/JetBrainsAnnotations.cs` (vendored copy, so consumers don't need the NuGet package) | © JetBrains s.r.o. — [JetBrains/JetBrains.Annotations](https://github.com/JetBrains/ExternalAnnotations) | MIT |

## Dependencies

Runtime and editor dependencies the package compiles against. See
`Documentation~/getting-started/installation.md` for the full dependency table with
installation guidance.

| Project | Author | Used for | License |
|---|---|---|---|
| [UniTask](https://github.com/Cysharp/UniTask) | Cysharp | async/await throughout the async, asset-management, and tweening areas | MIT |
| [LitMotion](https://github.com/annulusgames/LitMotion) (+ LitMotion.Extensions) | Annulus Games | the tweening area and UI behaviours | MIT |
| Input System, SRP Core, TextMeshPro | Unity Technologies | keyboard shortcuts, rendering utilities, editor UI | Unity Companion License |
| [Odin Inspector](https://odininspector.com/) | Sirenix | inspector attributes and editor drawers | Commercial (Unity Asset Store) |
| Microsoft.Extensions.DependencyInjection / Options / Configuration / Logging | Microsoft | the asset-management area's DI registration surface | MIT |

## Companion projects

| Project | Relationship |
|---|---|
| Vecerdi.Extensions.UnityCore.Analyzers | Companion Roslyn source generator providing `[Subscribable]` code generation; required for `Notifiable<T>` consumers |
| [Vecerdi.Extensions.Logging](https://github.com/TeodorVecerdi/Vecerdi.Extensions.Logging) | Sibling logging library used by the editor assembly's tooling |
