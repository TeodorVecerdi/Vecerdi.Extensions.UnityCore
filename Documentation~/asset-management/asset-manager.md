---
title: The asset manager
description: Creating an AssetManager, acquiring assets, reference counts, the keep-alive time, threads, and disposal.
order: 1
tags: [asset-management]
sources:
  - Vecerdi.Extensions.UnityCore/AssetManagement/AssetManager.cs
  - Vecerdi.Extensions.UnityCore/AssetManagement/AssetManagerOptions.cs
  - Vecerdi.Extensions.UnityCore/AssetManagement/IAssetManager.cs
  - Vecerdi.Extensions.UnityCore/AssetManagement/IAssetManagerDiagnostics.cs
  - Vecerdi.Extensions.UnityCore/AssetManagement/Extensions/AssetManagementServiceCollectionExtensions.cs
  - Vecerdi.Extensions.UnityCore/AssetManagement/Extensions/AssetLoaderAssetManagerExtensions.cs
  - Vecerdi.Extensions.UnityCore/AssetManagement/Handles/AssetHandle.cs
  - Vecerdi.Extensions.UnityCore.Tests/AssetManagement/
---

# The asset manager

An `AssetManager` loads Unity objects and shares them. You ask it for an asset with a
[key](keys-and-loaders.md) and get back a [handle](handles.md). Every request for the same key
`Id` gets the same loaded object, and the object is destroyed after the last handle to it has
been disposed. Use one manager for the whole application, so that everything shares the same
loaded assets.

`IAssetManager`, `AssetManager` and `AssetManagerOptions` are in the
`Vecerdi.Extensions.UnityCore.AssetManagement` namespace. The extension methods are in
`Vecerdi.Extensions.UnityCore.AssetManagement.Extensions`.

```csharp
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Vecerdi.Extensions.UnityCore.AssetManagement;
using Vecerdi.Extensions.UnityCore.AssetManagement.Extensions;

public sealed class ItemIcons : MonoBehaviour {
    private AssetManager m_AssetManager = null!;

    private void Awake() {
        m_AssetManager = new AssetManager();
        m_AssetManager.RegisterDefaultLoaders();
    }

    public async UniTask<AssetHandle<Texture2D>> LoadIconAsync(string filePath, CancellationToken cancellationToken) {
        var key = new FileTexture2DKey(filePath);
        return await m_AssetManager.AcquireAsync(key, cancellationToken);
    }

    private void OnDestroy() {
        m_AssetManager.Dispose();
    }
}
```

The caller of `LoadIconAsync` owns the returned handle and disposes it when the icon is no longer
shown.

## Creating the manager

### Directly

Both constructor arguments are optional:

```csharp
var assetManager = new AssetManager(new AssetManagerOptions { KeepAliveOnZeroRefs = TimeSpan.FromSeconds(2) });
assetManager.RegisterDefaultLoaders();
```

| Parameter | Description |
|---|---|
| `options` | The [options](#options). `null` uses the defaults |
| `logger` | An `ILogger<AssetManager>`. `null` turns logging off |

A new manager has no loaders. `RegisterDefaultLoaders()` registers the
[built-in texture and sprite loaders](keys-and-loaders.md#built-in-keys-and-loaders). The code
that creates the manager also [disposes it](#disposing-the-manager).

### With Microsoft.Extensions.DependencyInjection

`AddAssetManager` registers the manager in an `IServiceCollection`:

```csharp
using Microsoft.Extensions.DependencyInjection;
using Vecerdi.Extensions.UnityCore.AssetManagement.Extensions;

services.AddAssetManager(
    options => options.KeepAliveOnZeroRefs = TimeSpan.FromSeconds(2),
    assetManager => assetManager.RegisterLoader(new FileAudioClipLoader()));
```

`FileAudioClipLoader` is the example loader from [Keys and loaders](keys-and-loaders.md#writing-a-loader).

It registers `IAssetManager` and `IAssetManagerDiagnostics` as singletons that resolve to the same
`AssetManager`, and returns the service collection. Both parameters are optional:

| Parameter | Description |
|---|---|
| `configureOptions` | Sets the [options](#options) before the manager is created |
| `configure` | Runs after the built-in loaders are registered. Register your own loaders here |

The manager logs through `ILogger<AssetManager>` if the container can resolve one, and does not
log otherwise. The container disposes the manager when the container itself is disposed.

Calling `AddAssetManager` again registers nothing: the first registration stays.

`AddAssetManager` uses only `Microsoft.Extensions.DependencyInjection.Abstractions` and
`Microsoft.Extensions.Logging.Abstractions`, which ship with Unity. The package does not include
a container.

## Options

| Member | Default | Description |
|---|---|---|
| `KeepAliveOnZeroRefs` | 1 second | How long an asset is kept after its last reference is released. `null` also means 1 second |
| `InitialCapacity` | `1024` | The initial capacity of the manager's table of assets |

## Members

`IAssetManager` has three members:

| Member | Description |
|---|---|
| `AcquireAsync<T>(IAssetKey<T>, CancellationToken)` | Returns a handle to the asset the key identifies, loading it if needed |
| `RegisterLoader<T, TKey>(IAssetLoader<T, TKey>)` | Registers the loader for one asset type and key type. A second loader for the same pair replaces the first |
| `TryGetReferenceCount(string, out int)` | Gets the current reference count of an `Id`. Returns `false` if the manager holds no asset with that `Id` |

`AssetManager` adds `Dispose()` and `DisposeAsync()`
([disposing the manager](#disposing-the-manager)) and `DumpState()` ([diagnostics](#diagnostics)).

## Acquiring assets

`AcquireAsync` looks the asset up by the key's `Id`:

- If the manager has no asset with that `Id`, it starts the loader registered for the asset type
  and the key's type.
- If the asset is loaded, or is still loading, the call uses it. Calls made while a load is
  running wait for that one load.

Each call that succeeds adds one reference and returns a new `AssetHandle<T>`. Disposing the
handle releases that reference.

```csharp
using var first = await assetManager.AcquireAsync(new FileTexture2DKey(filePath), cancellationToken);
using var second = await assetManager.AcquireAsync(new FileTexture2DKey(filePath), cancellationToken);
// first.Asset and second.Asset are the same Texture2D. The file was loaded once.
```

`AcquireAsync` throws:

| Exception | When |
|---|---|
| `ArgumentNullException` | The key or its `Id` is `null` |
| `InvalidOperationException` | No loader is registered for the asset type and the key's type |
| `InvalidOperationException` | The `Id` is already in use for an asset of another type |
| `OperationCanceledException` | The cancellation token was cancelled before the load finished |
| The loader's exception | The load failed |

A call that throws holds no reference afterwards.

When a load fails, every call waiting for it gets the exception, and the manager forgets the
`Id`. The next `AcquireAsync` for it starts a new load.

Cancelling the token stops that one call from waiting. It does not stop the load, because other
callers may be waiting for the same load. The manager cancels a load when no caller holds a
reference to it and the keep-alive time has passed, or when the manager is disposed.

## Reference counts and the keep-alive time

The reference count of an asset is the number of handles to it that have not been disposed.
`AcquireAsync` and [`Clone()`](handles.md#cloning) each add one, and disposing a handle removes
one.

When the count reaches zero, the manager waits for `KeepAliveOnZeroRefs` and then destroys the
asset. If the asset is acquired or cloned during that time, the manager keeps it and returns the
same object. This avoids a reload when something releases an asset and asks for it again shortly
afterwards, such as a list row that scrolls out of view and back in.

After the asset is destroyed, the next `AcquireAsync` for its `Id` loads it again.

## When an asset is destroyed

The manager destroys the Unity object first, on the main thread. It then disposes the asset's
[dependencies](keys-and-loaders.md#dependencies) in reverse order. A dependency whose last
reference this was is destroyed without a keep-alive time of its own. For example, a texture that
only a sprite was using is destroyed together with the sprite.

## Threads

`AcquireAsync`, `RegisterLoader`, `TryGetReferenceCount`, `Clone()` and disposing a handle can be
called from any thread. The manager always destroys Unity objects on the main thread, so the last
handle to an asset can be disposed on a background thread.

A loader is called on the thread of the `AcquireAsync` call that starts the load. See
[writing a loader](keys-and-loaders.md#writing-a-loader).

## Diagnostics

`TryGetReferenceCount` is meant for tests and logging:

```csharp
if (assetManager.TryGetReferenceCount(key.Id, out var references)) {
    Debug.Log($"{key.Id} has {references} references");
}
```

`IAssetManagerDiagnostics` has one method, `DumpState()`. It writes one debug-level log line for
each asset the manager holds, with the asset's `Id`, type, reference count, whether it has
finished loading, its number of dependencies, and whether it is waiting out the keep-alive time.
`AssetManager` implements the interface, and `AddAssetManager` registers it. Without a logger,
`DumpState()` writes nothing.

## Disposing the manager

`AssetManager` implements `IDisposable` and `IAsyncDisposable`. `Dispose()` does the following:

- Destroys every loaded asset, whatever its reference count.
- Cancels the token of every load that is still running.

It can be called from any thread and never waits for the main thread. Called on the main thread,
it destroys the objects before it returns. Called on another thread, it queues the destruction
for the main thread's next update and returns. `DisposeAsync()` calls `Dispose()` and completes
immediately.

> [!WARNING]
> Handles that are still alive when the manager is disposed refer to destroyed assets. Their
> `Asset` property returns `null`, and `Clone()` throws
> `ObjectDisposedException`. Disposing such a handle is still safe. `AcquireAsync` on a disposed
> manager throws `ObjectDisposedException`.

## See also

- [Handles](handles.md): what `AcquireAsync` returns, and who disposes it.
- [Keys and loaders](keys-and-loaders.md): the built-in keys and loaders, and writing your own.
- [Textures and sprites](textures-and-sprites.md): extension methods that load a texture or a
  sprite from a file in one call.
