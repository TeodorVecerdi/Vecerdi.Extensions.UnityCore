# Acknowledgements

This package includes code from other projects and depends on others. The licence names below are
summaries. Each project's own licence text is the authority.

## Included code

| Code | Where | From | Licence |
|---|---|---|---|
| The JetBrains.Annotations attributes | `Core/Polyfills/JetBrainsAnnotations.cs`, and two more at the end of `Core/Polyfills/ThrowHelpers.cs` | [JetBrains.Annotations](https://github.com/JetBrains/JetBrains.Annotations), © JetBrains s.r.o. | MIT |
| `HexConverter` | `Core/HexConverter.cs` | Adapted from `System.HexConverter` in [dotnet/runtime](https://github.com/dotnet/runtime), © .NET Foundation and contributors | MIT |
| `ValueStringBuilder` | `Core/Text/ValueStringBuilder.cs` | [dotnet/runtime](https://github.com/dotnet/runtime), © .NET Foundation and contributors | MIT |
| Span `Split` and `SplitAny` | `Core/Polyfills/MemoryExtensionsPolyfills.cs` | Ported from .NET 9 in [dotnet/runtime](https://github.com/dotnet/runtime), © .NET Foundation and contributors | MIT |

## Dependencies

| Project | Author | Used for | Licence |
|---|---|---|---|
| [UniTask](https://github.com/Cysharp/UniTask) | Cysharp | Async code throughout the `Vecerdi.Extensions.UnityCore` assembly | MIT |
| Microsoft.Extensions.Logging.Abstractions, Microsoft.Extensions.DependencyInjection.Abstractions | Microsoft | The loggers, and the asset manager's logging and service registration. Unity ships both with the editor | MIT |

`Documentation~/getting-started/installation.md` describes how to install them.
