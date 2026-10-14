---
title: Asset management
description: The ref-counted, load-deduplicating async asset system — keys, loaders, and handles.
order: 0
tags: [index, asset-management]
---

# Asset management

The asset management area answers "how do I load a Unity object from disk (or derive one from
another loaded object) without loading it twice, and without leaking it?" Assets are addressed
by string-keyed [keys](keys-and-loaders.md) rather than paths or references, loaded once no
matter how many callers ask for the same key concurrently, and kept alive by reference count.
It works with or without dependency injection, and needs no NuGet package either way.

At the center is [`IAssetManager`](asset-manager.md): registered by `AddAssetManager` and
consumed via `[Inject]`, or constructed directly as `new AssetManager()`. Calling `AcquireAsync` with a
[key](keys-and-loaders.md) returns an [`AssetHandle<T>`](handles.md): concurrent acquires of the
same key's ID share one in-flight load, and each returned handle holds one reference. Dropping
the last handle doesn't destroy the asset immediately — it survives a short grace period so a
caller that releases and immediately re-acquires (a common pattern when a UI element scrolls out
and back into view) gets the same instance back instead of paying for a reload.

The package ships keys and loaders for the common case — textures from disk and sprites derived
from them — plus the [convenience extensions](textures-and-sprites.md) that wrap them into a
one-line `LoadTextureAsync`/`LoadSpriteAsync` call. Writing a loader for your own asset type is a
small interface to implement; see [keys and loaders](keys-and-loaders.md).

## Articles

| Article | What it covers |
|---|---|
| [The asset manager](asset-manager.md) | `IAssetManager`, registration, `AcquireAsync` semantics, ref-counting, disposal, diagnostics |
| [Handles](handles.md) | `AssetHandle<T>`, `IAssetHandle`, cloning, equality, ownership patterns |
| [Keys and loaders](keys-and-loaders.md) | `IAssetKey<T>`, the built-in keys and loaders, writing a custom loader |
| [Textures and sprites](textures-and-sprites.md) | The `AssetManagerExtensions` convenience layer for loading textures and sprites |

## Types at a glance

| Type | Documented in |
|---|---|
| `IAssetManager`, `AssetManagerOptions`, `IAssetManagerDiagnostics` | [The asset manager](asset-manager.md) |
| `AssetHandle<T>`, `IAssetHandle` | [Handles](handles.md) |
| `IAssetKey<T>`, `IAssetLoader<T, TKey>`, `LoadResult<T>`, `FileTexture2DKey`, `SpriteFromTexture2DKey`, `SpriteFromTextureHandleKey` | [Keys and loaders](keys-and-loaders.md) |
| `AssetManagerExtensions` | [Textures and sprites](textures-and-sprites.md) |
