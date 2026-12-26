---
title: Keys and loaders
description: IAssetKey<T> and IAssetLoader<T, TKey>, the built-in texture and sprite keys and loaders, dependencies, and writing a loader.
order: 3
tags: [asset-management]
sources:
  - Vecerdi.Extensions.UnityCore/AssetManagement/Keys/
  - Vecerdi.Extensions.UnityCore/AssetManagement/Loaders/
  - Vecerdi.Extensions.UnityCore/AssetManagement/Loading/
  - Vecerdi.Extensions.UnityCore/AssetManagement/PathUtilities.cs
  - Vecerdi.Extensions.UnityCore/AssetManagement/AssetManager.cs
  - Vecerdi.Extensions.UnityCore/AssetManagement/Extensions/AssetLoaderAssetManagerExtensions.cs
  - Documentation~/assets/FileAudioClipLoader.cs
---

# Keys and loaders

A key describes an asset: what to load, and with which settings. A loader creates the asset for
one type of key. The [asset manager](asset-manager.md) finds the loader for a key, loads each
key `Id` once, and counts the references to the result. Write a key and a loader when you want
the manager to handle an asset type the package has no loader for.

`IAssetKey<T>`, `IAssetLoader<T, TKey>`, `LoadResult<T>` and the built-in keys are in the
`Vecerdi.Extensions.UnityCore.AssetManagement` namespace. The built-in loaders are in
`Vecerdi.Extensions.UnityCore.AssetManagement.Loaders`.

```csharp
using UnityEngine;
using Vecerdi.Extensions.UnityCore.AssetManagement;
using Vecerdi.Extensions.UnityCore.AssetManagement.Extensions;

var assetManager = new AssetManager();
assetManager.RegisterDefaultLoaders(); // the built-in loaders

var key = new FileTexture2DKey(filePath, new TextureOptions { FilterMode = FilterMode.Point });
using var handle = await assetManager.AcquireAsync(key, cancellationToken);
```

## Keys

`IAssetKey<T>` has one member, where `T` is the asset type and derives from `UnityEngine.Object`:

| Member | Description |
|---|---|
| `Id` | A string that identifies the asset. It must not be `null` |

The manager compares keys only by `Id`. Two keys with the same `Id` are the same asset: one load,
one object, one reference count. An `Id` has to follow two rules:

- **The same request gives the same `Id`.** Do not include anything that changes between calls,
  such as a timestamp or a hash code.
- **Every setting that changes the result is in the `Id`.** If two keys with different settings
  have the same `Id`, the second caller gets the asset that was loaded for the first.

An `Id` belongs to one asset type. Acquiring an `Id` that is in use for another asset type throws
`InvalidOperationException`, so start each `Id` with a prefix for its kind of asset.

A key also carries whatever its loader needs to do the load. A record is enough for a key that
needs nothing but the `Id`:

```csharp
public sealed record ItemModelKey(string Id) : IAssetKey<GameObject>;
```

## Built-in keys and loaders

`RegisterDefaultLoaders()` (in `Vecerdi.Extensions.UnityCore.AssetManagement.Extensions`)
registers three loaders. [`AddAssetManager`](asset-manager.md#with-microsoftextensionsdependencyinjection)
calls it for you.

| Key | Asset | Loader |
|---|---|---|
| `FileTexture2DKey` | A `Texture2D` read from an image file | `FileTexture2DLoader` |
| `SpriteFromTexture2DKey` | A `Sprite` made from the texture that a texture key identifies | `SpriteFromTexture2DKeyLoader` |
| `SpriteFromTextureHandleKey` | A `Sprite` made from a texture you already have a handle to | `SpriteFromTextureHandleLoader` |

The [texture and sprite extension methods](textures-and-sprites.md) create these keys for you.
Each key exposes its constructor arguments as public read-only fields, and the sprite keys also the
`Rect` they use.

### FileTexture2DKey

```csharp
new FileTexture2DKey(filePath)
new FileTexture2DKey(filePath, new TextureOptions { MipChain = false })
```

[Loading a texture](textures-and-sprites.md#loading-a-texture) describes `TextureOptions` and its
defaults.

The `Id` contains the file path and every setting:

```
tex2d://d:/game/icons/sword.png?nr=1&mip=1&l=0&wrap=1&filter=1&aniso=1
```

For the `Id`, the path is made absolute, backslashes become `/`, and on Windows and macOS the
path is lowercased, because their file systems ignore case by default. There,
`Icons/Sword.png` and `icons/sword.png` give the same `Id`. The
constructor throws `ArgumentException` if the path is `null`, empty or white space.

The same file with different settings is a different asset, and is loaded separately.

`FileTexture2DLoader` reads the file with `UnityWebRequestTexture` and names the texture after
the file. It throws `FileNotFoundException` if the file does not exist, and
`InvalidOperationException` if the file cannot be loaded as a texture.

A relative path is resolved against the current directory, both for the `Id` and when the file
is loaded.

### SpriteFromTexture2DKey and SpriteFromTextureHandleKey

Both keys take [`SpriteOptions`](textures-and-sprites.md#loading-a-sprite) after the texture:

```csharp
new SpriteFromTexture2DKey(textureKey, new SpriteOptions { Rect = rect })

new SpriteFromTextureHandleKey(textureHandle)
new SpriteFromTextureHandleKey(textureHandle, new SpriteOptions { PixelsPerUnit = 32.0f })
```

The keys differ in where the texture comes from:

- `SpriteFromTexture2DKey` takes an `IAssetKey<Texture2D>`. Its loader acquires the texture from
  the manager, which loads it if needed. The texture's size is not known when the key is created, so
  the options need a `Rect`. The constructor throws `ArgumentException` without one.
- `SpriteFromTextureHandleKey` takes an `AssetHandle<Texture2D>`. Its loader clones the handle.
  Your own handle is untouched, and you still dispose it.

The `Id` of both is `sprite://`, followed by the texture's `Id` and every sprite setting. The two
kinds of key give the same `Id` for the same texture and settings, so they share one sprite.

Both loaders create the sprite on the main thread, name it after the texture with `_sprite`
added, and make the texture a [dependency](#dependencies) of the sprite. The texture stays loaded
for as long as the sprite does.

## Dependencies

A loader returns a `LoadResult<T>`: the asset, and optionally the handles of other assets it
needs. Those handles are the asset's dependencies. The manager keeps them while the asset is
loaded and disposes them, in reverse order, after it destroys the asset.

| Member | Description |
|---|---|
| `new LoadResult<T>(asset, dependencies)` | Creates a result. `dependencies` is an optional `IReadOnlyList<IAssetHandle>`. Throws `ArgumentNullException` if `asset` is `null` |
| `LoadResult<T>.From(asset, params IAssetHandle[])` | Creates a result from handles passed as arguments |
| `Asset`, `Dependencies` | The values passed in |

A handle passed as a dependency belongs to the manager from then on. Pass a handle the loader
acquired or cloned itself, and do not dispose it after returning.

## Writing a loader

A loader implements `IAssetLoader<T, TKey>`, which has one method:

```csharp
UniTask<LoadResult<T>> LoadAsync(IAssetManager assetManager, TKey key, CancellationToken cancellationToken);
```

The following key and loader load an audio clip from a file. The same code is in
[`FileAudioClipLoader.cs`](../assets/FileAudioClipLoader.cs), ready to copy.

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
        using var request = UnityWebRequestMultimedia.GetAudioClip(new Uri(Path.GetFullPath(key.FilePath)), key.AudioType);
        try {
            await request.SendWebRequest().ToUniTask(cancellationToken: cancellationToken);
        } catch (UnityWebRequestException ex) {
            throw new InvalidOperationException($"Failed to load audio clip from '{key.FilePath}': {ex.Error}", ex);
        }

        var clip = DownloadHandlerAudioClip.GetContent(request);
        clip.name = Path.GetFileName(key.FilePath);
        return new LoadResult<AudioClip>(clip);
    }
}
```

Register the loader once, then acquire with the key:

```csharp
assetManager.RegisterLoader(new FileAudioClipLoader());

// m_Music is an AssetHandle<AudioClip> field. Dispose it when the clip is no longer needed.
m_Music = await assetManager.AcquireAsync(new FileAudioClipKey(filePath, AudioType.WAV), cancellationToken);
m_AudioSource.clip = m_Music.Asset;
m_AudioSource.Play();
```

With `AddAssetManager`, register it in the `configure` callback:

```csharp
services.AddAssetManager(configure: assetManager => assetManager.RegisterLoader(new FileAudioClipLoader()));
```

A loader has to follow these rules:

- **Throw when the load fails.** Every caller waiting for the asset gets the exception, and the
  next acquire of the `Id` calls the loader again. Do not return a `null` or destroyed asset.
- **Switch to the main thread before calling Unity APIs that need it.** The loader runs on the
  thread of the `AcquireAsync` call that started the load. Call
  `await UniTask.SwitchToMainThread(cancellationToken)` first, as the sprite loaders do.
- **Pass the cancellation token to everything you await.** The token belongs to the manager. It
  is cancelled when no caller holds a reference to the asset and the keep-alive time has passed,
  or when the manager is disposed. A token that a caller passes to `AcquireAsync` does not reach
  the loader.
- **Dispose what you acquired if you then fail.** The manager only receives dependencies through
  a returned `LoadResult<T>`. If the loader acquires a handle and then throws, it has to dispose
  that handle itself.

The last rule looks like this in a loader that acquires another asset. `ItemMaterialKey` is a
key with a `TexturePath` field and a `Shader` field:

```csharp
public async UniTask<LoadResult<Material>> LoadAsync(IAssetManager assetManager, ItemMaterialKey key, CancellationToken cancellationToken) {
    var texture = await assetManager.AcquireAsync(new FileTexture2DKey(key.TexturePath), cancellationToken);
    try {
        await UniTask.SwitchToMainThread(cancellationToken);
        var material = new Material(key.Shader) { mainTexture = texture.Asset };
        return LoadResult<Material>.From(material, texture);
    } catch {
        texture.Dispose();
        throw;
    }
}
```

### How the manager finds a loader

The manager keeps one loader for each pair of asset type and key type. `AcquireAsync` looks up
the pair made of `T` and the runtime type of the key, and the match is exact. A loader registered
for a base key type is not used for a derived key.

`RegisterLoader` replaces any loader already registered for the same pair. Register a loader for
a built-in pair after `RegisterDefaultLoaders()` to replace the built-in one.

## See also

- [The asset manager](asset-manager.md): acquiring, reference counts, and when assets are
  destroyed.
- [Handles](handles.md): cloning a handle, and who disposes it.
- [Textures and sprites](textures-and-sprites.md): extension methods that create the built-in
  keys for you.
