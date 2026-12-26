---
title: Asset management
description: Loading Unity objects at runtime through a manager that shares each loaded asset and counts references to it.
order: 0
tags: [index, asset-management]
---

# Asset management

This area loads Unity objects at runtime, such as a texture from an image file, and manages their
lifetime. It has four parts:

- A [key](keys-and-loaders.md) describes an asset. Its `Id` string identifies the asset.
- A [loader](keys-and-loaders.md) creates the asset for one type of key.
- The [asset manager](asset-manager.md) loads each `Id` once, however many callers ask for it,
  and counts the references to it.
- A [handle](handles.md) is one reference to a loaded asset. Disposing the handle releases the
  reference.

When the last handle to an asset is disposed, the manager keeps the asset for a short time (one
second by default) and then destroys it. If the asset is acquired again within that time, the
same object is returned and nothing is loaded.

The package includes keys and loaders for textures read from image files and for sprites made
from those textures, with [extension methods](textures-and-sprites.md) that load either in one
call. Other asset types need a key and a loader of your own.

## Articles

| Article | What it covers |
|---|---|
| [The asset manager](asset-manager.md) | Creating the manager, acquiring assets, reference counts, the keep-alive time, threads, and disposal |
| [Handles](handles.md) | `AssetHandle<T>` and `IAssetHandle`, keeping a handle, cloning, and equality |
| [Keys and loaders](keys-and-loaders.md) | `IAssetKey<T>`, the built-in keys and loaders, dependencies, and writing a loader |
| [Textures and sprites](textures-and-sprites.md) | `LoadTextureAsync`, `LoadSpriteAsync` and `CreateSpriteAsync` |

## Types at a glance

| Type | Documented in |
|---|---|
| `IAssetManager`, `AssetManager`, `AssetManagerOptions`, `IAssetManagerDiagnostics` | [The asset manager](asset-manager.md) |
| `AssetManagementServiceCollectionExtensions` (`AddAssetManager`) | [The asset manager](asset-manager.md) |
| `AssetHandle<T>`, `AssetHandle`, `IAssetHandle` | [Handles](handles.md) |
| `IAssetKey<T>`, `IAssetLoader<T, TKey>`, `LoadResult<T>` | [Keys and loaders](keys-and-loaders.md) |
| `FileTexture2DKey`, `SpriteFromTexture2DKey`, `SpriteFromTextureHandleKey` | [Keys and loaders](keys-and-loaders.md) |
| `FileTexture2DLoader`, `SpriteFromTexture2DKeyLoader`, `SpriteFromTextureHandleLoader` | [Keys and loaders](keys-and-loaders.md) |
| `AssetLoaderAssetManagerExtensions` (`RegisterDefaultLoaders`) | [Keys and loaders](keys-and-loaders.md) |
| `AssetManagerExtensions`, `TextureOptions`, `SpriteOptions` | [Textures and sprites](textures-and-sprites.md) |
