---
title: Keys and loaders
description: IAssetKey and IAssetLoader — the cache-identity contract, the built-in keys and loaders, and writing your own.
order: 3
tags: [asset-management]
sources:
  - AssetManagement/Keys/
  - AssetManagement/Loaders/
  - AssetManagement/Loading/IAssetLoader.cs
  - AssetManagement/Loading/LoadResult.cs
  - AssetManagement/PathUtilities.cs
  - AssetManagement/Extensions/AssetLoaderAssetManagerExtensions.cs
---

# Keys and loaders

The asset manager doesn't know how to load anything. A key (`IAssetKey<T>`) *describes* an asset
— what to load and with which parameters — and a loader (`IAssetLoader<T, TKey>`) knows how to
resolve keys of one concrete type into a loaded `T`. The manager's job is only to match a key to
its registered loader, dedupe by the key's `Id`, and ref-count the result. The package ships keys
and loaders for textures and sprites; anything else is a small interface away.

## The Id contract

`IAssetKey<T>` has a single member:

```csharp
public interface IAssetKey<T> where T : Object {
    string Id { get; } // unique, stable ID used for caching/ref-counting
}
```

`Id` is the cache identity — the only thing the manager compares. Two keys with the same `Id`
*are* the same asset: they share one load, one instance, one reference count. That gives the
contract its two rules:

- **Stable.** The same logical request must always produce the same `Id`. Don't include anything
  volatile (timestamps, object hash codes) — you'd defeat deduplication.
- **Parameter-encoding.** Every parameter that changes the loaded result must appear in the `Id`.
  If two differently-parameterized keys collide on `Id`, the second caller silently receives the
  first caller's asset.

`FileTexture2DKey` is the worked example. Its `Id` is a URI-style string encoding the normalized
path and every texture setting:

```
tex2d://d:/media/posters/inception.jpg?nr=1&mip=1&l=0&wrap=0&filter=1&aniso=1
```

The path is normalized first — made absolute, backslashes flattened to `/`, and lowercased on
Windows — so `posters\a.jpg` and `D:\Media\Posters\A.JPG` resolve to the same asset when they
name the same file. The query string encodes readability, mip chain, linear color space, wrap
mode, filter mode, and aniso level: request the same file with a different filter mode and you
correctly get a distinct asset. Keys expose their parameters as public readonly fields alongside
`Id`, which is what the loader reads at load time.

## Built-in keys and loaders

Three key/loader pairs are registered by [`AddAssetManager`](asset-manager.md), or by
`RegisterDefaultLoaders()` on an `AssetManager` you construct yourself:

| Key | Loads | Loader |
|---|---|---|
| `FileTexture2DKey` | `Texture2D` from a file on disk | `FileTexture2DLoader` |
| `SpriteFromTexture2DKey` | `Sprite` from a texture *key* | `SpriteFromTexture2DKeyLoader` |
| `SpriteFromTextureHandleKey` | `Sprite` from a texture *asset handle* you already hold | `SpriteFromTextureHandleLoader` |

`FileTexture2DLoader` loads through `UnityWebRequestTexture` with a `file://` URI, applying the
key's readability, mip-chain, and linear settings at download time and the wrap mode, filter
mode, and aniso level to the resulting texture, which is named after the file. A missing file
throws `FileNotFoundException`; a failed request throws `InvalidOperationException` — either way
the acquire faults rather than returning a broken asset handle.

The two sprite loaders differ in where the texture comes from. `SpriteFromTexture2DKeyLoader`
acquires the texture itself, by passing the key's nested `IAssetKey<Texture2D>` back into the
manager — a nested acquire, deduped like any other. `SpriteFromTextureHandleLoader` skips the
load entirely: the key carries an `AssetHandle<Texture2D>` the caller already holds, and the
loader `Clone()`s it to take its own reference. Both then hop to the main thread, call
`Sprite.Create`, and return the sprite with the texture's asset handle registered as a
*dependency* — which is what keeps the texture alive exactly as long as the sprite.

## Dependencies

A loader returns a `LoadResult<T>`: the asset plus an optional list of asset handles the asset
depends on. The manager stores those with the entry and disposes them (in reverse order) when
the entry itself is [disposed](asset-manager.md) — dependency lifetime management comes for
free. `LoadResult<T>.From(asset, handles)` is the convenient params form:

```csharp
return LoadResult<T>.From(sprite, textureHandle); // sprite owns one texture reference
```

A loader that acquires dependencies must clean up after itself on failure: if it throws after
taking a handle, no `LoadResult` ever reaches the manager, so nothing will dispose that handle
for it. The built-in sprite loaders wrap creation in try/catch, dispose the texture's asset
handle, and rethrow.

## Writing a custom loader

Implement `IAssetLoader<T, TKey>` for your key type and register it in `AddAssetManager`'s
`configure` callback (or call `RegisterLoader` on an `AssetManager` you constructed). A complete pair for audio clips (compile-verified copyable file:
[`assets/FileAudioClipLoader.cs`](../assets/FileAudioClipLoader.cs)):

```csharp
using System;
using System.IO;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using Vecerdi.Extensions.UnityCore.AssetManagement;

public sealed class FileAudioClipKey(string filePath, AudioType audioType) : IAssetKey<AudioClip> {
    public string Id { get; } = $"audio://{Path.GetFullPath(filePath).Replace('\\', '/').ToLowerInvariant()}?type={(int)audioType}";

    public readonly string FilePath = filePath;
    public readonly AudioType AudioType = audioType;
}

public sealed class FileAudioClipLoader : IAssetLoader<AudioClip, FileAudioClipKey> {
    public async UniTask<LoadResult<AudioClip>> LoadAsync(IAssetManager assetManager, FileAudioClipKey key, CancellationToken cancellationToken) {
        using var request = await UnityWebRequestMultimedia.GetAudioClip(new Uri($"file://{key.FilePath}"), key.AudioType)
            .SendWebRequest()
            .ToUniTask(cancellationToken: cancellationToken);
        if (request.result is not UnityWebRequest.Result.Success) {
            throw new InvalidOperationException($"Failed to load audio clip from '{key.FilePath}': {request.error}");
        }

        var clip = DownloadHandlerAudioClip.GetContent(request);
        clip.name = Path.GetFileName(key.FilePath);
        return new LoadResult<AudioClip>(clip);
    }
}
```

```csharp
services.AddAssetManager(configure: assetManager => {
    assetManager.RegisterLoader(new FileAudioClipLoader());
});
```

The rules a loader lives by:

- **Report failure by throwing.** The manager faults the shared load, every waiting acquire
  observes the exception, and the entry is cleaned up. Never return a broken or null asset.
- **Switch to the main thread before Unity APIs that require it.** `AcquireAsync` doesn't
  guarantee which thread invokes the loader; call
  `await UniTask.SwitchToMainThread(cancellationToken)` before `Sprite.Create` and friends, as the
  sprite loaders do. (`UnityWebRequest`-based loading is main-thread-safe via its awaiter.)
- **Honor the cancellation token** by passing it through to every awaited operation.
- **Dispose acquired dependencies on failure** before rethrowing, as described above.

Loader lookup is exact: one loader per `(T, concrete key type)` pair, matched on the key's
runtime type — a loader registered for a key base type won't be found for a derived key.
Registering a second loader for the same pair replaces the first, which is how you'd override a
built-in.

## See also

- [The asset manager](asset-manager.md) — registration, deduplication, and entry lifetime.
- [Handles](handles.md) — `Clone()` and dependency ownership.
- [Textures and sprites](textures-and-sprites.md) — the convenience wrappers over the built-in
  keys.
