---
title: Textures and sprites
description: LoadTextureAsync, LoadSpriteAsync and CreateSpriteAsync, extension methods that load a texture or a sprite from an image file.
order: 4
tags: [asset-management]
sources:
  - Vecerdi.Extensions.UnityCore/AssetManagement/Extensions/AssetManagerExtensions.cs
  - Vecerdi.Extensions.UnityCore/AssetManagement/Keys/FileTexture2DKey.cs
  - Vecerdi.Extensions.UnityCore/AssetManagement/Keys/SpriteFromTextureHandleKey.cs
  - Vecerdi.Extensions.UnityCore/AssetManagement/Loaders/FileTexture2DLoader.cs
  - Vecerdi.Extensions.UnityCore/AssetManagement/Loaders/SpriteFromTextureHandleLoader.cs
  - Vecerdi.Extensions.UnityCore.Tests/AssetManagement/AssetManagerLifecycleTests.cs
---

# Textures and sprites

`AssetManagerExtensions` has extension methods that load a `Texture2D` or a `Sprite` from an
image file through the [asset manager](asset-manager.md). Use them to show images that are not
part of the build, such as files in a user folder. They create the
[built-in keys](keys-and-loaders.md#built-in-keys-and-loaders) for you, so the manager needs the
built-in loaders registered.

The methods are in the `Vecerdi.Extensions.UnityCore.AssetManagement.Extensions` namespace.

```csharp
using UnityEngine;
using Vecerdi.Extensions.UnityCore.AssetManagement;
using Vecerdi.Extensions.UnityCore.AssetManagement.Extensions;

var icon = await assetManager.LoadSpriteAsync(filePath, cancellationToken);
image.sprite = icon.Asset;

// Later, when the image no longer shows the sprite:
icon.Dispose();
```

Every method returns a [handle](handles.md) that the caller owns and disposes.
[Keeping a handle](handles.md#keeping-a-handle) shows a component that does this. Ten images that
show the same file share one `Sprite` and one `Texture2D`, and each holds its own handle.

| Method | Description |
|---|---|
| `assetManager.LoadTextureAsync(filePath, ...)` | Loads a `Texture2D` from an image file |
| `assetManager.LoadSpriteAsync(filePath, ...)` | Loads the file as a texture and creates a `Sprite` from it |
| `textureHandle.CreateSpriteAsync(assetManager, ...)` | Creates a `Sprite` from a texture you already have a handle to |

Each method has a short overload that takes only a `CancellationToken` after its first argument,
and an overload with optional settings. In the second, `cancellationToken` is the last optional
parameter, so pass it by name.

Pass an absolute file path. The methods throw `ArgumentException` if the path is `null`, empty or
white space, `FileNotFoundException` if the file does not exist, and `InvalidOperationException`
if the file cannot be loaded as a texture.

## Loading a texture

```csharp
using var icon = await assetManager.LoadTextureAsync(filePath, cancellationToken);

using var pixelArt = await assetManager.LoadTextureAsync(filePath, nonReadable: false,
    filterMode: FilterMode.Point, cancellationToken: cancellationToken);
```

| Parameter | Default | Description |
|---|---|---|
| `nonReadable` | `true` | Whether the texture's pixel data is unavailable to scripts. Pass `false` to read pixels |
| `mipChain` | `true` | Whether the texture has mipmaps |
| `linear` | `false` | Whether the file holds linear colour data. `false` means sRGB |
| `wrapMode` | `TextureWrapMode.Clamp` | The texture's wrap mode |
| `filterMode` | `FilterMode.Bilinear` | The texture's filter mode |
| `anisoLevel` | `1` | The texture's anisotropic filtering level |

All the settings are part of the key's `Id`. The same file with different settings is a different
asset: it is loaded again and gives a second `Texture2D`. The texture is named after the file.

## Loading a sprite

`LoadSpriteAsync` loads the file as a texture and creates a sprite from it. You get one handle,
for the sprite. The sprite keeps the texture loaded, and the texture is destroyed together with
the sprite unless something else holds a handle to it.

```csharp
using var icon = await assetManager.LoadSpriteAsync(filePath, cancellationToken);

using var panel = await assetManager.LoadSpriteAsync(filePath, pixelsPerUnit: 32.0f,
    border: new Vector4(8.0f, 8.0f, 8.0f, 8.0f), cancellationToken: cancellationToken);
```

The settings are the arguments of `Sprite.Create`:

| Parameter | Default | Description |
|---|---|---|
| `rect` | The whole texture | The part of the texture the sprite uses, in pixels |
| `pivot` | `(0.5, 0.5)` | The pivot, relative to the rect |
| `pixelsPerUnit` | `100.0f` | How many texture pixels make one world unit |
| `extrude` | `0` | How far the sprite mesh extends outwards |
| `meshType` | `SpriteMeshType.FullRect` | The type of sprite mesh |
| `border` | `default` | The border sizes for a sliced sprite |

All the settings are part of the sprite key's `Id`, so the same file with the same settings gives
the same `Sprite`. The sprite is named after the texture, with `_sprite` added.

> [!NOTE]
> `LoadSpriteAsync` loads its texture with the default texture settings, the same ones
> `LoadTextureAsync` uses, so with default settings the two methods share one texture. To choose
> the texture settings for a sprite, load the texture yourself and call `CreateSpriteAsync`.

## Creating a sprite from a loaded texture

`CreateSpriteAsync` is an extension method on `AssetHandle<Texture2D>`. It takes the manager, the
same optional settings as `LoadSpriteAsync`, and a cancellation token. Use it to choose the
texture settings, or to create several sprites from one texture:

```csharp
using var atlas = await assetManager.LoadTextureAsync(filePath,
    filterMode: FilterMode.Point, cancellationToken: cancellationToken);

using var sword = await atlas.CreateSpriteAsync(assetManager,
    rect: new Rect(0.0f, 0.0f, 32.0f, 32.0f), cancellationToken: cancellationToken);
using var shield = await atlas.CreateSpriteAsync(assetManager,
    rect: new Rect(32.0f, 0.0f, 32.0f, 32.0f), cancellationToken: cancellationToken);
```

Each sprite takes its own reference to the texture. You can dispose the texture handle as soon as
the sprites are created, and the texture stays loaded until the last sprite made from it is
destroyed.

`CreateSpriteAsync` throws `ObjectDisposedException` if the texture handle is disposed.

## See also

- [The asset manager](asset-manager.md): how assets are shared, and the keep-alive time.
- [Handles](handles.md): keeping and disposing the handles these methods return.
- [Keys and loaders](keys-and-loaders.md): the keys these methods create, and loaders for other
  asset types.
