---
title: Handles
description: AssetHandle<T>, one counted reference to a loaded asset, and how to keep, clone and compare handles.
order: 2
tags: [asset-management]
sources:
  - Vecerdi.Extensions.UnityCore/AssetManagement/Handles/AssetHandle.cs
  - Vecerdi.Extensions.UnityCore/AssetManagement/Handles/AssetHandle{T}.cs
  - Vecerdi.Extensions.UnityCore/AssetManagement/Handles/IAssetHandle.cs
  - Vecerdi.Extensions.UnityCore/AssetManagement/AssetManager.cs
  - Vecerdi.Extensions.UnityCore.Tests/AssetManagement/AssetManagerLifecycleTests.cs
---

# Handles

An `AssetHandle<T>` is one reference to an asset loaded by the
[asset manager](asset-manager.md). You read the asset from the handle, and you dispose the handle
when you no longer need the asset. The asset is shared: every handle for the same key `Id` gives
the same object. The manager destroys the asset after all its handles have been disposed and the
[keep-alive time](asset-manager.md#reference-counts-and-the-keep-alive-time) has passed.

The handle types are in the `Vecerdi.Extensions.UnityCore.AssetManagement` namespace.

```csharp
using UnityEngine;
using Vecerdi.Extensions.UnityCore.AssetManagement;
using Vecerdi.Extensions.UnityCore.AssetManagement.Extensions;

using var icon = await assetManager.LoadTextureAsync(filePath, cancellationToken);
Debug.Log($"{icon.Asset.width} x {icon.Asset.height}");
// The handle is disposed at the end of the scope, which releases the reference.
```

Handles are created by the manager. Their constructors are not public.

## Members

| Member | Description |
|---|---|
| `Asset` | The loaded asset. Throws `ObjectDisposedException` if the handle is disposed |
| `UntypedAsset` | The asset as a `UnityEngine.Object`, or `null` if the handle is disposed |
| `Id` | The `Id` of the key the asset was acquired with |
| `AssetType` | The asset type the `Id` was acquired as, which is `typeof(T)` |
| `IsDisposed` | Whether the handle has been disposed |
| `Clone()` | Adds a reference to the asset and returns a new handle for it. Throws `ObjectDisposedException` if the handle is disposed |
| `Dispose()` | Releases the handle's reference. Further calls do nothing |

`AssetHandle<T>` derives from the abstract class `AssetHandle`, which implements `IAssetHandle`.
`IAssetHandle` has every member in the table except `Asset`, and its `Clone()` returns an
`IAssetHandle`. Use it to hold handles of different asset types together. A loader uses it to
list an asset's [dependencies](keys-and-loaders.md#dependencies).

`Dispose()` and `Clone()` can be called from any thread.

## Keeping a handle

Each handle has one owner, and the owner disposes it. A handle that is never disposed keeps its
asset loaded until the manager is disposed.

When the asset is needed for longer than one method, keep the handle in a field and dispose it
when the owner is destroyed or shows something else:

```csharp
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using Vecerdi.Extensions.UnityCore.AssetManagement;
using Vecerdi.Extensions.UnityCore.AssetManagement.Extensions;

public sealed class ItemSlot : MonoBehaviour {
    [SerializeField] private Image m_Image = null!;

    private IAssetManager m_AssetManager = null!;
    private AssetHandle<Sprite>? m_Icon;

    public void Initialize(IAssetManager assetManager) {
        m_AssetManager = assetManager;
    }

    public async UniTask ShowIconAsync(string filePath, CancellationToken cancellationToken) {
        var icon = await m_AssetManager.LoadSpriteAsync(filePath, cancellationToken);
        m_Image.sprite = icon.Asset;

        m_Icon?.Dispose(); // release the previous icon after the new one is shown
        m_Icon = icon;
    }

    private void OnDestroy() {
        m_Icon?.Dispose();
        m_Icon = null;
    }
}
```

The previous handle is disposed after the new sprite is assigned, so the image never shows a
destroyed sprite.

> [!WARNING]
> Do not keep the object from `Asset` after disposing its handle. Once the last handle is
> disposed and the keep-alive time has passed, the object is destroyed.

## Cloning

`Clone()` gives you a second handle to the same asset, with its own reference. Use it when you
receive a handle that someone else owns and you need the asset for longer than they might keep
it:

```csharp
public void ShowIcon(AssetHandle<Sprite> icon) {
    m_Icon?.Dispose();
    m_Icon = icon.Clone(); // the caller still owns and disposes its own handle
    m_Image.sprite = m_Icon.Asset;
}
```

The clone and the original are independent. Disposing one does not affect the other.

## Equality

Two `AssetHandle<T>` instances are equal when they refer to the same loaded asset. This is true
for a handle and its clone, and for handles from separate `AcquireAsync` calls that shared one
load. `Equals`, `==`, `!=` and `GetHashCode` all follow this rule, so handles can be used as
dictionary keys.

Equality does not depend on whether a handle is disposed.

If an asset is destroyed and its `Id` is loaded again later, handles to the new object are not
equal to handles to the old one.

## See also

- [The asset manager](asset-manager.md): reference counts, the keep-alive time, and what happens
  to handles when the manager is disposed.
- [Keys and loaders](keys-and-loaders.md): how a loader gives an asset dependencies.
- [Textures and sprites](textures-and-sprites.md): the `LoadTextureAsync` and `LoadSpriteAsync`
  methods used on this page.
