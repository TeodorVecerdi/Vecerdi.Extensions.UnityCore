---
title: Textures and sprites
description: The AssetManagerExtensions convenience layer — LoadTextureAsync, LoadSpriteAsync, and CreateSpriteAsync.
order: 4
tags: [asset-management]
sources:
  - AssetManagement/Extensions/AssetManagerExtensions.cs
  - AssetManagement/Keys/FileTexture2DKey.cs
  - AssetManagement/Keys/SpriteFromTextureHandleKey.cs
---

# Textures and sprites

Loading an image from disk and showing it is the asset manager's bread and butter, so
`AssetManagerExtensions` (in `Vecerdi.Extensions.UnityCore.AssetManagement.Extensions`) wraps the
[built-in keys](keys-and-loaders.md) into one-line calls: `LoadTextureAsync` and
`LoadSpriteAsync` on `IAssetManager`, and `CreateSpriteAsync` on an `AssetHandle<Texture2D>` you
already hold. These are C# 14 extension members — bring the namespace in with a `using` and they
appear as instance methods.

```csharp
using Vecerdi.Extensions.UnityCore.AssetManagement;
using Vecerdi.Extensions.UnityCore.AssetManagement.Extensions;

using var handle = await assetManager.LoadSpriteAsync(filePath, cancellationToken);
image.sprite = handle.Asset;
```

Each method comes in two shapes: a minimal overload taking just the path and a
`CancellationToken`, and a full-parameter overload exposing everything the underlying key
encodes. All the parameters participate in the key's `Id`, so two calls with different settings
are two distinct cached assets.

## Loading textures

`LoadTextureAsync` builds a `FileTexture2DKey` and acquires it — nothing more:

| Parameter | Default | Description |
|---|---|---|
| `nonReadable` | `true` | Discard the CPU-side copy after upload; set `false` if you need `GetPixels` |
| `mipChain` | `true` | Generate mipmaps |
| `linear` | `false` | Treat the file as linear rather than sRGB color data |
| `wrapMode` | `Repeat` | Texture wrap mode |
| `filterMode` | `Bilinear` | Texture filter mode |
| `anisoLevel` | `1` | Anisotropic filtering level |

```csharp
using var handle = await assetManager.LoadTextureAsync(filePath, nonReadable: false, filterMode: FilterMode.Point, cancellationToken: cancellationToken);
```

## Loading sprites

`LoadSpriteAsync` composes two acquires: it loads the texture, then acquires a sprite built from
it via a `SpriteFromTextureHandleKey`. The intermediate texture asset handle is disposed inside
the call — the sprite's entry holds its own [dependency](keys-and-loaders.md) reference to the
texture — so you end up owning exactly one handle, the sprite's, and the texture lives precisely
as long as the sprite does.

The full overload exposes the `Sprite.Create` parameters:

| Parameter | Default | Description |
|---|---|---|
| `rect` | full texture | The region of the texture to use |
| `pivot` | `(0.5, 0.5)` | Pivot point relative to the rect |
| `pixelsPerUnit` | `100` | Pixels-to-world-units ratio |
| `extrude` | `0` | Edge extrusion in pixels |
| `meshType` | `FullRect` | Tight or full-rect sprite mesh |
| `border` | `default` | 9-slice border sizes |

The main sample below is MediaVault's `TmdbImageLoader`, condensed: a loader object that owns one
sprite handle at a time, swapping in the newly loaded image and releasing the previous one only
after the swap — so the on-screen sprite is never destroyed while it's still visible:

```csharp
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vecerdi.Extensions.UnityCore.AssetManagement;
using Vecerdi.Extensions.UnityCore.AssetManagement.Extensions;

public sealed class PosterLoader(IAssetManager assetManager) : IDisposable {
    private AssetHandle<Sprite>? m_AssetHandle;

    public async UniTask<Sprite?> LoadPosterAsync(string filePath, CancellationToken cancellationToken) {
        var currentHandle = m_AssetHandle;
        m_AssetHandle = null;
        try {
            var newHandle = await assetManager.LoadSpriteAsync(filePath, cancellationToken);
            if (newHandle.UntypedAsset == null) {
                newHandle.Dispose();
                return null;
            }

            m_AssetHandle = newHandle;
            return m_AssetHandle.Asset;
        } finally {
            currentHandle?.Dispose();
        }
    }

    public void Dispose() {
        m_AssetHandle?.Dispose();
        m_AssetHandle = null;
    }
}
```

Because the sprite is deduplicated by key `Id`, ten cards showing the same poster share one
`Sprite` and one `Texture2D` — each `PosterLoader` just holds its own reference. And thanks to
the manager's [keep-alive window](asset-manager.md), the release-then-reload that happens when a
card scrolls out of view and straight back in doesn't hit the disk again.

## Sprites from a texture you already hold

When you already have an `AssetHandle<Texture2D>` — you loaded the texture for inspection, or you
need several differently-parameterized sprites from one image — `CreateSpriteAsync` skips the
texture load and builds the sprite directly from your handle:

```csharp
using var textureHandle = await assetManager.LoadTextureAsync(filePath, cancellationToken);

// Two sprites sharing one texture: full image and a 9-sliced variant.
using var fullSprite = await textureHandle.CreateSpriteAsync(assetManager, cancellationToken: cancellationToken);
using var slicedSprite = await textureHandle.CreateSpriteAsync(assetManager, border: new Vector4(8, 8, 8, 8), cancellationToken: cancellationToken);
```

It takes the same optional parameters as `LoadSpriteAsync` and behaves the same way: each sprite
entry clones your texture asset handle as its dependency, so disposing `textureHandle` afterwards
is safe — the texture survives until the last sprite built from it is released.

## See also

- [The asset manager](asset-manager.md) — acquisition, deduplication, and the keep-alive window.
- [Handles](handles.md) — the ownership and swap patterns used above.
- [Keys and loaders](keys-and-loaders.md) — the keys these extensions construct under the hood.
