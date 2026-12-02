---
title: Extensions
description: Extension methods for objects, strings, spans, and Unity types — fake-null handling, slugs, zero-allocation splitting, and vector helpers.
order: 0
tags: [index, extensions]
---

# Extensions

The extensions area collects the package's general-purpose extension methods — the ones that
don't belong to a larger system like [errors](../errors/README.md) or
[asset management](../asset-management/README.md). The headliner is
[`OrNull`](object-extensions.md), which converts Unity's destroyed-but-not-null objects into
real `null` so `?.` and `??` behave; the rest cover URL slugs and indentation for strings,
zero-allocation span splitting, and small conveniences for textures and vectors.

Everything here lives in the `Vecerdi.Extensions.UnityCore.Extensions` namespace and is
synchronous. The async-flavored extensions — cancellation helpers, delayed and throttled calls,
and the awaited-LINQ operators — live in the [async area](../async/README.md); collection-shaped
helpers (`IReadOnlyList<T>`, `IEnumerable<T>`, `HashSet<T>`) are documented with the
[collections area](../collections/collection-extensions.md).

## Articles

| Article | What it covers |
|---|---|
| [Object extensions](object-extensions.md) | `OrNull` fake-null conversion, `GetOrAddComponent`, `DestroyObject` |
| [String extensions](string-extensions.md) | `ToSlug` URL-friendly slugs, `Indent` |
| [Span extensions](span-extensions.md) | `Split`/`SplitAny` over `ReadOnlySpan<T>` and the `SpanSplitEnumerator<T>` ref struct |
| [Unity extensions](unity-extensions.md) | `CreateSprite` on `Texture2D`, `WithX`/`WithY`/`WithZ`/`WithW` on vectors |

## Types at a glance

| Type | Documented in |
|---|---|
| `ObjectExtensions` | [Object extensions](object-extensions.md) |
| `StringExtensions` | [String extensions](string-extensions.md) |
| `MemoryExtensionsPolyfills`, `SpanSplitEnumerator<T>` | [Span extensions](span-extensions.md) |
| `TextureExtensions`, `VectorExtensions` | [Unity extensions](unity-extensions.md) |
