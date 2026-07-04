---
title: Handles
description: AssetHandle and IAssetHandle — the ref-counted ticket to a loaded asset, cloning, disposal, and equality.
order: 2
tags: [asset-management]
sources:
  - AssetManagement/Handles/
  - AssetManagement/AssetManager.cs
  - AssetManagement/Loaders/SpriteFromTextureHandleLoader.cs
---

# Handles

An `AssetHandle<T>` is what [`AcquireAsync`](asset-manager.md) returns: your ticket to a loaded
asset and, at the same time, one reference keeping it alive. The asset behind a key is shared —
every acquire of the same `Id` sees the same `Texture2D` or `Sprite` instance — but each handle
is owned by exactly one caller, and disposing it releases exactly one reference. Ownership is
the whole design: whoever holds a handle is responsible for disposing it, and the asset lives
until every holder has done so (plus the manager's [keep-alive window](asset-manager.md)).

```csharp
using Vecerdi.Extensions.UnityCore.AssetManagement;
using Vecerdi.Extensions.UnityCore.AssetManagement.Extensions;

using var textureHandle = await assetManager.LoadTextureAsync(filePath, cancellationToken);
material.mainTexture = textureHandle.Asset;
// leaving the scope disposes the handle; the texture survives only if someone else holds one
```

## The surface

`AssetHandle<T>` extends the abstract `AssetHandle`, which implements the untyped `IAssetHandle`
interface:

| Member | Description |
|---|---|
| `Asset` | The loaded asset; throws `ObjectDisposedException` once the handle is disposed |
| `UntypedAsset` | The asset as `Object?`; returns `null` instead of throwing when disposed |
| `Id` | The key `Id` this handle was acquired with |
| `AssetType` | The asset's type (`typeof(T)`) |
| `IsDisposed` | Whether this handle has been disposed |
| `Clone()` | Retains the asset (+1 reference) and returns a new independent handle |
| `Dispose()` | Releases this handle's reference; idempotent |

`Asset` and `UntypedAsset` deliberately disagree about disposal: `Asset` is unforgiving because
reading through a disposed handle is a lifetime bug, while `UntypedAsset` is the soft probe —
`handle.UntypedAsset == null` is a safe way to ask "is there still something here?" without a
try/catch, and being typed as Unity's `Object?` it also catches a destroyed-but-not-collected
object the way Unity's `==` does.

`Dispose` is idempotent: the first call releases the reference, every later call is a no-op. That
makes `using` blocks, defensive double-disposes in teardown paths, and `finally` cleanup all safe.

`IAssetHandle` is the type-erased form — `Clone()` on the interface returns `IAssetHandle` — and
is what loaders use to declare [dependencies](keys-and-loaders.md) of mixed asset types.

## Storing an asset beyond the acquiring scope

A handle returned by `AcquireAsync` is often consumed and disposed in one method. When the asset
must outlive that scope — a sprite assigned to a card that stays on screen — store the handle in
a field and dispose it when the owner goes away. This is exactly what MediaVault's
`TmdbImageLoader` does, including the swap idiom that keeps the previous image alive until the
new one is ready:

```csharp
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vecerdi.Extensions.UnityCore.AssetManagement;
using Vecerdi.Extensions.UnityCore.AssetManagement.Extensions;

public sealed class ImageSlot(IAssetManager assetManager) : IDisposable {
    private AssetHandle<Sprite>? m_AssetHandle;

    public async UniTask<Sprite?> LoadAsync(string filePath, CancellationToken cancellationToken) {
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
            currentHandle?.Dispose(); // the old image is released only after the new one is in place
        }
    }

    public void Dispose() {
        m_AssetHandle?.Dispose();
        m_AssetHandle = null;
    }
}
```

If you were handed an asset through someone else's handle and need your own claim on it, don't
store their handle — `Clone()` it. The clone takes its own reference, so the original owner
disposing theirs can't pull the asset out from under you. The package's own
`SpriteFromTextureHandleLoader` follows this rule: the key carries the caller's texture handle,
and the loader clones it to make the sprite's dependency reference rather than holding one it
doesn't own:

```csharp
var textureDependency = key.TextureHandle.Clone(); // our own reference, independent of the caller's
```

`Clone()` on a disposed handle throws `ObjectDisposedException`. Cloning also cancels a pending
delayed disposal, the same way a fresh acquire does — a clone taken during the
[keep-alive window](asset-manager.md) revives the entry.

## Equality

`AssetHandle<T>` implements `IEquatable<AssetHandle<T>>`, with `==`/`!=` operators to match. Two
handles are equal when they refer to the same internal entry — that is, the same loaded asset
under the same `Id`. A clone equals its original, and two handles from separate `AcquireAsync`
calls for the same key are equal too. Equality ignores disposal state: a disposed handle still
equals a live one for the same entry. `GetHashCode` follows the same identity, so handles work as
dictionary keys for per-asset bookkeeping.

## See also

- [The asset manager](asset-manager.md) — how references, the keep-alive window, and disposal
  interact.
- [Keys and loaders](keys-and-loaders.md) — how loaders attach dependency handles to a loaded
  asset.
- [Textures and sprites](textures-and-sprites.md) — the convenience layer used in the sample
  above.
