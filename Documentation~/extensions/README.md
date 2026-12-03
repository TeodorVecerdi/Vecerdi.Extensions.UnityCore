---
title: Extensions
description: Extension methods for Unity objects, strings, spans, textures, vectors and MathF.
order: 0
tags: [index, extensions]
---

# Extensions

This area has the package's general extension methods:

- The [object extensions](object-extensions.md) turn a destroyed Unity object into `null`, get
  or add a component, and destroy an object in play mode or edit mode.
- The [string extensions](string-extensions.md) build a URL slug from text and indent a block
  of lines.
- The [span extensions](span-extensions.md) split a `ReadOnlySpan<T>` without allocating.
- The [Unity extensions](unity-extensions.md) create a sprite from a texture, replace one
  component of a vector, and clamp a float to the range 0 to 1.

All of them are in the `Vecerdi.Extensions.UnityCore.Extensions` namespace, except the span
methods, which are in `System`.

Extension methods for `IReadOnlyList<T>`, `IEnumerable<T>` and `HashSet<T>` are documented under
[collection extensions](../collections/collection-extensions.md). Extension methods for async
code are in the [async area](../async/README.md).

## Articles

| Article | What it covers |
|---|---|
| [Object extensions](object-extensions.md) | `OrNull`, `GetOrAddComponent` and `DestroyObject` |
| [String extensions](string-extensions.md) | `ToSlug` and `Indent` |
| [Span extensions](span-extensions.md) | `Split` and `SplitAny` on `ReadOnlySpan<T>` |
| [Unity extensions](unity-extensions.md) | `CreateSprite`, `WithX` to `WithW` on vectors, and `MathF.Clamp01` |

## Types at a glance

| Type | Documented in |
|---|---|
| `ObjectExtensions` | [Object extensions](object-extensions.md) |
| `StringExtensions` | [String extensions](string-extensions.md) |
| `MemoryExtensionsPolyfills`, `SpanSplitEnumerator<T>` | [Span extensions](span-extensions.md) |
| `TextureExtensions`, `VectorExtensions`, `MathFExtensions` | [Unity extensions](unity-extensions.md) |
