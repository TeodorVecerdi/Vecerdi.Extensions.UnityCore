---
title: Textures and sprites
description: LoadTextureAsync, LoadSpriteAsync and CreateSpriteAsync, extension methods that load a texture or a sprite from an image file.
order: 4
tags: [asset-management]
sources:
  - Vecerdi.Extensions.UnityCore/AssetManagement/Extensions/AssetManagerExtensions.cs
  - Vecerdi.Extensions.UnityCore/AssetManagement/TextureOptions.cs
  - Vecerdi.Extensions.UnityCore/AssetManagement/SpriteOptions.cs
  - Vecerdi.Extensions.UnityCore/AssetManagement/Keys/FileTexture2DKey.cs
  - Vecerdi.Extensions.UnityCore/AssetManagement/Keys/SpriteFromTextureHandleKey.cs
  - Vecerdi.Extensions.UnityCore/AssetManagement/Loaders/FileTexture2DLoader.cs
  - Vecerdi.Extensions.UnityCore/AssetManagement/Loaders/SpriteFromTextureHandleLoader.cs
  - Vecerdi.Extensions.UnityCore.Tests/AssetManagement/AssetManagerLifecycleTests.cs
  - Vecerdi.Extensions.UnityCore.Tests/AssetManagement/TextureAndSpriteOptionsTests.cs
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
and an overload that also takes options. `TextureOptions` describes a texture and `SpriteOptions` a
sprite. A new value of either has the defaults, so set only what differs, and pass `null` for the
defaults. The short overloads use the defaults.

Pass an absolute file path. The methods throw `ArgumentException` if the path is `null`, empty or
white space, `FileNotFoundException` if the file does not exist, and `InvalidOperationException`
if the file cannot be loaded as a texture.

## Loading a texture

```csharp
using var icon = await assetManager.LoadTextureAsync(filePath, cancellationToken);

var options = new TextureOptions { NonReadable = false, FilterMode = FilterMode.Point };
using var pixelArt = await assetManager.LoadTextureAsync(filePath, options, cancellationToken);
```

| `TextureOptions` | Default | Description |
|---|---|---|
| `NonReadable` | `true` | Whether the texture's pixel data is unavailable to scripts. Set it to `false` to read pixels |
| `MipChain` | `true` | Whether the texture has mipmaps |
| `Linear` | `false` | Whether the file holds linear colour data. `false` means sRGB |
| `WrapMode` | `TextureWrapMode.Clamp` | The texture's wrap mode |
| `FilterMode` | `FilterMode.Bilinear` | The texture's filter mode |
| `AnisoLevel` | `1` | The texture's anisotropic filtering level |

Every option is part of the key's `Id`. The same file with different options is a different
asset: it is loaded again and gives a second `Texture2D`. The texture is named after the file.

## Loading a sprite

`LoadSpriteAsync` loads the file as a texture and creates a sprite from it. You get one handle,
for the sprite. The sprite keeps the texture loaded, and the texture is destroyed together with
the sprite unless something else holds a handle to it.

```csharp
using var icon = await assetManager.LoadSpriteAsync(filePath, cancellationToken);

var options = new SpriteOptions { PixelsPerUnit = 32.0f, Border = new Vector4(8.0f, 8.0f, 8.0f, 8.0f) };
using var panel = await assetManager.LoadSpriteAsync(filePath, options, null, cancellationToken);
```

The options are the arguments of `Sprite.Create`:

| `SpriteOptions` | Default | Description |
|---|---|---|
| `Rect` | The whole texture | The part of the texture the sprite uses, in pixels |
| `Pivot` | `(0.5, 0.5)` | The pivot, relative to the rect |
| `PixelsPerUnit` | `100.0f` | How many texture pixels make one world unit |
| `Extrude` | `0` | How far the sprite mesh extends outwards |
| `MeshType` | `SpriteMeshType.FullRect` | The type of sprite mesh |
| `Border` | `default` | The border sizes for a sliced sprite |

Every option is part of the sprite key's `Id`, so the same file with the same options gives
the same `Sprite`. The sprite is named after the texture, with `_sprite` added.

The parameter after the sprite's options says how the texture under the sprite is loaded:

```csharp
// Drawn at about its own size, so it needs no mipmaps.
using var poster = await assetManager.LoadSpriteAsync(filePath, null,
    new TextureOptions { MipChain = false }, cancellationToken);
```

`LoadSpriteAsync` and `LoadTextureAsync` share one texture for the same file and the same
`TextureOptions`.

## Creating a sprite from a loaded texture

`CreateSpriteAsync` is an extension method on `AssetHandle<Texture2D>`. It takes the manager, the
same `SpriteOptions` as `LoadSpriteAsync`, and a cancellation token. Use it to create several
sprites from one texture:

```csharp
using var atlas = await assetManager.LoadTextureAsync(filePath,
    new TextureOptions { FilterMode = FilterMode.Point }, cancellationToken);

using var sword = await atlas.CreateSpriteAsync(assetManager,
    new SpriteOptions { Rect = new Rect(0.0f, 0.0f, 32.0f, 32.0f) }, cancellationToken);
using var shield = await atlas.CreateSpriteAsync(assetManager,
    new SpriteOptions { Rect = new Rect(32.0f, 0.0f, 32.0f, 32.0f) }, cancellationToken);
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
