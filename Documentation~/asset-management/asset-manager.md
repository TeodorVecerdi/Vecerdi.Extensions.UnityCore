---
title: The asset manager
description: IAssetManager — registration, AcquireAsync semantics, ref-counting, disposal, and diagnostics.
order: 1
tags: [asset-management]
sources:
  - AssetManagement/AssetManager.cs
  - AssetManagement/AssetManagerOptions.cs
  - AssetManagement/IAssetManager.cs
  - AssetManagement/IAssetManagerDiagnostics.cs
  - AssetManagement/Extensions/AssetManagementServiceCollectionExtensions.cs
  - AssetManagement/Handles/AssetHandle.cs
  - AssetManagement/Handles/AssetHandle{T}.cs
---

# The asset manager

`IAssetManager` is the entry point of the asset management system: register [keys](keys-and-loaders.md)
of a given type once, then call `AcquireAsync` to get a ref-counted [`AssetHandle<T>`](handles.md)
to the asset it identifies. The implementation, `AssetManager`, works with or without dependency
injection: register it in a container, or construct one yourself. Either way, use one instance for
the whole application, so ref-counts and the load cache are shared.

Nothing here needs a NuGet package. The only `Microsoft.Extensions` types involved come from
`Microsoft.Extensions.Logging.Abstractions` and `Microsoft.Extensions.DependencyInjection.Abstractions`,
which Unity ships with the editor (BCL extensions, 6000.6 and later) and references in every assembly.

## Registering the asset manager

`AddAssetManager` (in `Vecerdi.Extensions.UnityCore.AssetManagement.Extensions`) registers
`IAssetManager` (and `IAssetManagerDiagnostics`, the same instance) as a singleton and registers the
built-in loaders (`FileTexture2DLoader`, `SpriteFromTexture2DKeyLoader`, `SpriteFromTextureHandleLoader`
— see [keys and loaders](keys-and-loaders.md)). It logs through `ILogger<AssetManager>` when the
container has logging, and the container disposes it. Call it once from service configuration:

```csharp
using Microsoft.Extensions.DependencyInjection;
using Vecerdi.Extensions.UnityCore.AssetManagement.Extensions;

ServiceManager.RegisterServices((services, configuration) => {
    services.AddAssetManager();
});
```

Both callbacks are optional. `configureOptions` sets the [options](#options), for example by binding
a configuration section (that needs `Microsoft.Extensions.Configuration.Binder` in your project, not
in this package); `configure` runs after the built-in loaders are registered, so it's the place to
register your own:

```csharp
services.AddAssetManager(
    options => configuration.GetSection("AssetManager").Bind(options),
    assetManager => assetManager.RegisterLoader(new MyCustomLoader()));
```

Consume it the same way as any other injected service:

```csharp
using Vecerdi.Extensions.UnityCore.AssetManagement;

public class MediaCard : BaseMonoBehaviour {
    [Inject] internal IAssetManager AssetManager { get; set; } = null!;
}
```

## Without dependency injection

Construct it directly; both arguments are optional (default options, and no logging):

```csharp
using Vecerdi.Extensions.UnityCore.AssetManagement;
using Vecerdi.Extensions.UnityCore.AssetManagement.Extensions;

var assetManager = new AssetManager(new AssetManagerOptions { KeepAliveOnZeroRefs = TimeSpan.FromSeconds(2) });
assetManager.RegisterDefaultLoaders();
assetManager.RegisterLoader(new MyCustomLoader());
```

Whoever constructs it owns it: keep the one instance somewhere every consumer can reach it, and
dispose it when you're done (see [disposing the manager](#disposing-the-manager)).

## Options

`AssetManagerOptions`, set through `AddAssetManager`'s `configureOptions` or passed to the
constructor:

| Member | Default | Description |
|---|---|---|
| `KeepAliveOnZeroRefs` | `00:00:01` (1 second) | How long a released-to-zero asset is kept alive before it's actually disposed |
| `InitialCapacity` | `1024` | Initial capacity of the internal entry dictionary |

## Acquiring assets

`AcquireAsync<T>` takes an [`IAssetKey<T>`](keys-and-loaders.md) and a `CancellationToken`, and
returns a `UniTask<AssetHandle<T>>`:

```csharp
using Vecerdi.Extensions.UnityCore.AssetManagement;

var key = new FileTexture2DKey(filePath);
using var handle = await assetManager.AcquireAsync(key, cancellationToken);
var texture = handle.Asset;
```

The key's `Id` is the cache identity: the first `AcquireAsync` for a given `Id` creates an entry
and kicks off the registered loader for that result/key type pair; every subsequent
`AcquireAsync` for the *same* `Id` — whether it arrives before or after the first load finishes —
attaches to the same entry instead of starting a second load. Concurrent callers racing to
acquire the same key therefore dedupe into one load and each get their own handle once it
completes. Requesting an `Id` under a different `T` than it was first registered with throws
`InvalidOperationException`.

Each successful `AcquireAsync` call increments the entry's reference count by one and returns a
fresh `AssetHandle<T>` tied to it; disposing that handle releases the reference (see
[Handles](handles.md)). If no loader is registered for the `(T, TKey)` pair, `AcquireAsync` throws
`InvalidOperationException`. If the caller's token is canceled while the load is in flight, or the
load itself throws, `AcquireAsync` propagates the exception and still balances the reference count
it took — the failure path releases the reference it retained up front, so a failed or canceled
acquire leaks nothing.

> [!NOTE]
> A key's `Id` must not be null — it's read the moment you call `AcquireAsync`, before anything
> else happens.

## Reference counting and the keep-alive window

An asset is loaded once and shared by every handle for its `Id`; it's only actually destroyed
after every handle referencing it has been disposed *and* the `KeepAliveOnZeroRefs` window has
elapsed with no new acquire. Releasing the last reference doesn't dispose synchronously — it
schedules a delayed disposal after `KeepAliveOnZeroRefs`. If a new `AcquireAsync` (or a
[`Clone()`](handles.md)) comes in for that `Id` before the delay elapses, the pending disposal is
canceled and the same loaded asset is handed out again, with no reload. This is what makes the
manager cheap for the "released and immediately re-requested" pattern — a card scrolling out of
and back into view, a view being torn down and rebuilt.

## Disposal

When an entry's reference count reaches zero and the keep-alive window elapses without revival,
the manager disposes it:

1. The entry's dependency handles (other `IAssetHandle`s the loader attached via
   [`LoadResult<T>`](keys-and-loaders.md)) are disposed in **reverse** order.
2. Execution switches to the main thread (`UniTask.SwitchToMainThread`).
3. The underlying Unity `Object` is destroyed.

Because disposal always hops to the main thread before touching the Unity object, releasing the
final handle to an asset is safe to do from a background thread.

## Thread safety

Structural changes to the manager's internal state — registering a loader, creating or removing
an entry — are serialized behind a single internal lock. Reference-count changes
(`AcquireAsync`'s initial retain, `Clone`'s retain, and `Dispose`'s release) use `Interlocked`
operations, so `AcquireAsync`, retaining, and releasing are all safe to call concurrently from any
thread. The loader's actual work runs outside the lock, so a slow load never blocks unrelated
`AcquireAsync`/release calls on other assets.

## Diagnostics

`TryGetReferenceCount(string id, out int referenceCount)` looks up the live reference count for
an `Id` without acquiring a handle — useful for assertions in tests or logging.

`IAssetManagerDiagnostics` is registered alongside `IAssetManager` (the same singleton implements
both) and exposes `DumpState()`, which logs every live entry — id, type, reference count, whether
it's loaded, its dependency count, and whether it's pending delayed disposal — at debug level.
Inject `IAssetManagerDiagnostics` when you want a diagnostics hook without pulling in the full
`IAssetManager` surface:

```csharp
using Vecerdi.Extensions.UnityCore.AssetManagement;

[Inject] internal IAssetManagerDiagnostics Diagnostics { get; set; } = null!;

Diagnostics.DumpState();
```

## Disposing the manager

`AssetManager` implements `IDisposable` and `IAsyncDisposable`, disposing every live entry
regardless of its reference count. `IAssetManager` itself doesn't expose either interface, but
because it's registered as a singleton via a factory, the built-in DI container tracks the
instance and disposes it automatically when the container is torn down — you don't need to call
it yourself in normal application shutdown. An `AssetManager` you constructed yourself is yours to
dispose.

Disposal never waits for the main thread, so it is safe from any thread, including code that is
itself blocking the main thread (the container's teardown is one). `Dispose()` and `DisposeAsync()`
do the same work: they release every entry's dependencies at once, then destroy the loaded objects
inline when called on the main thread, or post the destroys to the main thread's next update when
called from anywhere else (`DisposeAsync()` completes without waiting for them).

## See also

- [Handles](handles.md) — `AssetHandle<T>`, cloning, and ownership.
- [Keys and loaders](keys-and-loaders.md) — the key/loader contract and the built-in
  implementations.
- [Textures and sprites](textures-and-sprites.md) — the convenience layer for the common case.
