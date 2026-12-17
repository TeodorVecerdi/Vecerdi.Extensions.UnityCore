# Acknowledgements

This package includes code from other projects and depends on others. The licence names below are
summaries. Each project's own licence text is the authority.

## Included code

| Code | Where | From | Licence |
|---|---|---|---|
| The JetBrains.Annotations attributes | `Vecerdi.Extensions.Core/Annotations/JetBrainsAnnotations.cs` | [JetBrains.Annotations](https://github.com/JetBrains/JetBrains.Annotations), © JetBrains s.r.o. | MIT |
| `ValueStringBuilder` | `Vecerdi.Extensions.Core/Text/ValueStringBuilder.cs` | [dotnet/runtime](https://github.com/dotnet/runtime), © .NET Foundation and contributors | MIT |

## Dependencies

| Project | Author | Used for | Licence |
|---|---|---|---|
| [UniTask](https://github.com/Cysharp/UniTask) | Cysharp | Async code throughout the `Vecerdi.Extensions.UnityCore` assembly | MIT |
| Microsoft.Extensions.Logging.Abstractions, Microsoft.Extensions.DependencyInjection.Abstractions | Microsoft | The loggers, and the asset manager's logging and service registration. Unity ships both with the editor | MIT |

`Documentation~/getting-started/installation.md` describes how to install them.
