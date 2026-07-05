---
title: Artwork cache
description: Build a portrait-loading flow for a scrolling character roster, from registering the asset manager to sharing one sprite across two views.
order: 2
tags: [tutorials, asset-management]
sources:
  - AssetManagement/AssetManager.cs
  - AssetManagement/AssetManagerOptions.cs
  - AssetManagement/Extensions/AssetManagementServiceCollectionExtensions.cs
  - AssetManagement/Extensions/AssetManagerExtensions.cs
  - AssetManagement/Handles/
---

# Artwork cache

A scrolling roster of playable characters needs a portrait per card, loaded from disk, without
loading the same portrait twice when a hero appears in two lists and without leaking a
`Texture2D` every time a card scrolls out of view and back in. This tutorial builds a
`HeroPortraitCard` component using the [asset management](../asset-management/README.md) area:
register the [asset manager](../asset-management/asset-manager.md) once at startup, load each
portrait through [`LoadSpriteAsync`](../asset-management/textures-and-sprites.md), hold the
resulting [`AssetHandle<Sprite>`](../asset-management/handles.md) for as long as the card shows it,
and swap it out cleanly when the card is recycled for a different hero.

## What you'll build

A recyclable card that owns exactly one portrait handle at a time, disposes the old one only after
the new one is on screen, survives a fast-scrolling list without racing itself, and can hand a
*second* view an independent claim on the same sprite. The ownership rule the whole tutorial turns
on:

```
one card ── owns ─▶ one AssetHandle<Sprite> ── refs ─▶ shared Sprite (in the asset manager)
                                                            ▲
detail panel ── owns ─▶ Clone() of the handle ── refs ──────┘   (each view disposes its own claim)
```

<!-- CAPTURE: A game character-select or roster screen: a vertical or grid list of hero cards
     each with a portrait, name, and a small role icon, one card highlighted. Crop to three or
     four cards including the highlighted one. -->
![A character roster with per-card portraits](images/artwork-cache-roster.png)

## 1. Register the asset manager

`AddAssetManager` is the entry point — call it once, alongside the rest of the game's service
registration:

```csharp
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Vecerdi.Extensions.UnityCore.AssetManagement.Extensions;

public static class GameServiceCollectionExtensions {
    public static IServiceCollection AddGameServices(this IServiceCollection services, IConfiguration configuration) {
        services.AddAssetManager(configuration);
        return services;
    }
}
```

`AddAssetManager` binds `AssetManagerOptions` from the configuration's `"AssetManager"` section
and registers both `IAssetManager` — the type you inject everywhere else — and
`IAssetManagerDiagnostics` (for `DumpState`-style introspection) as singletons; see
[the asset manager](../asset-management/asset-manager.md) for the full registration story. This
tutorial only touches `IAssetManager`, resolved once at startup and handed to each card:

```csharp
public void Initialize(IAssetManager assetManager) {
    m_AssetManager = assetManager;
}
```

## 2. Load a portrait into the card

A minimal card just awaits `LoadSpriteAsync` and assigns the result:

```csharp
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using Vecerdi.Extensions.UnityCore.AssetManagement;
using Vecerdi.Extensions.UnityCore.AssetManagement.Extensions;

namespace Game.Roster;

public sealed class HeroPortraitCard : MonoBehaviour {
    [SerializeField] private Image m_PortraitImage = null!;

    private IAssetManager m_AssetManager = null!;
    private AssetHandle<Sprite>? m_PortraitHandle;

    public void Initialize(IAssetManager assetManager) {
        m_AssetManager = assetManager;
    }

    public async UniTask BindAsync(string portraitFilePath, CancellationToken cancellationToken) {
        var newHandle = await m_AssetManager.LoadSpriteAsync(portraitFilePath, cancellationToken);
        m_PortraitHandle = newHandle;
        m_PortraitImage.sprite = newHandle.Asset;
    }
}
```

This compiles and works the first time a card binds. It leaks the moment a recycled card binds a
*second* portrait: the old handle is overwritten without ever being disposed, so its reference
count never drops and the asset manager never schedules it for disposal. The next step fixes that.

## 3. Swap and dispose on rebind

Capture the current handle, clear the field, load the new one, and only dispose the old handle in
`finally` — after the swap, whether the load succeeded or not:

```csharp
public async UniTask BindAsync(string portraitFilePath, CancellationToken cancellationToken) {
    var currentHandle = m_PortraitHandle;
    m_PortraitHandle = null;
    try {
        var newHandle = await m_AssetManager.LoadSpriteAsync(portraitFilePath, cancellationToken);
        if (newHandle.UntypedAsset == null) {
            newHandle.Dispose();
            return;
        }

        m_PortraitHandle = newHandle;
        m_PortraitImage.sprite = m_PortraitHandle.Asset;
    } finally {
        currentHandle?.Dispose(); // released only after the new portrait is in place
    }
}

private void OnDestroy() {
    m_PortraitHandle?.Dispose();
    m_PortraitHandle = null;
}
```

The old portrait is never released while it might still be the one on screen, and
`newHandle.UntypedAsset == null` is the soft check for "the loader technically returned a handle
but there's nothing there" without a try/catch — see [Handles](../asset-management/handles.md) for
why `UntypedAsset` and `Asset` deliberately disagree about disposal.

## 4. Guard rebinds against a fast-scrolling list

A recycled card can be asked to bind a new portrait before the previous `LoadSpriteAsync` call
finishes — the list scrolled past it before its old load completed. Wrap the load in an
`AsyncHandler` scope the same way [the debounced search tutorial](debounced-search.md) guards its
query, so only the *latest* bind for this card instance can write into `m_PortraitHandle`:

```csharp
using Vecerdi.Extensions.UnityCore.Async;

private readonly AsyncHandler m_LoadHandler = new();

public async UniTask BindAsync(string portraitFilePath, CancellationToken cancellationToken) {
    using var scope = m_LoadHandler.Create(cancellationToken, destroyCancellationToken);

    var currentHandle = m_PortraitHandle;
    m_PortraitHandle = null;
    try {
        var newHandle = await m_AssetManager.LoadSpriteAsync(portraitFilePath, scope.Token);
        if (newHandle.UntypedAsset == null) {
            newHandle.Dispose();
            return;
        }

        m_PortraitHandle = newHandle;
        m_PortraitImage.sprite = m_PortraitHandle.Asset;
    } finally {
        currentHandle?.Dispose();
    }
}

private void OnDestroy() {
    m_PortraitHandle?.Dispose();
    m_PortraitHandle = null;
    m_LoadHandler.Cancel();
}
```

The two-token `Create` overload links the scope to both lifetimes: `cancellationToken` cancels the
scope if the caller driving the list (a screen transition, say) goes away, and
`destroyCancellationToken` cancels it if the card itself is destroyed — on top of the latest-wins
cancellation `Create` already gives for free.

## 5. Share one sprite between two views with Clone()

Sometimes two views legitimately want the same artwork at once — a large detail panel showing the
selected hero and the roster strip showing that same hero smaller. Don't hand the strip card the
detail panel's handle directly: if the detail panel unbinds and disposes it, the strip card's
`Image` would be left pointing at a disposed asset. `Clone()` takes an independent reference to the
same asset instead:

```csharp
public AssetHandle<Sprite> ShareHandle() {
    return m_PortraitHandle?.Clone() ?? throw new InvalidOperationException("No portrait is bound yet.");
}
```

The strip card stores the clone in its own `m_PortraitHandle` field and disposes it exactly like
any other handle it owns — through the same `BindAsync`/`OnDestroy` pair above, just skipping the
`LoadSpriteAsync` call:

```csharp
var sharedHandle = detailCard.ShareHandle();
m_PortraitHandle = sharedHandle;
m_PortraitImage.sprite = sharedHandle.Asset;
```

Both handles refer to the same entry in the asset manager and compare equal through
`AssetHandle<Sprite>`'s `IEquatable` implementation, but each one owns exactly one reference —
whichever view disposes first just drops that reference, and the sprite survives until the second
one disposes too. See [Handles](../asset-management/handles.md#equality) for the equality rules
this relies on.

<!-- CAPTURE: A game screen with a large hero detail panel on one side showing a big portrait, and
     a smaller roster strip on the other showing the same hero's portrait at thumbnail size — the
     same artwork in two places at once. Crop to include both views. -->
![The same portrait shared between a detail panel and a roster strip](images/artwork-cache-shared-portrait.png)

## 6. What the keep-alive window buys you

Scroll a card out of view and back in fast enough, and its `BindAsync` runs for the same
`portraitFilePath` twice: `Dispose()` on the old handle, then a fresh `LoadSpriteAsync` for what
is, from the asset manager's point of view, the exact same key. Without any special handling on the
card's part, this doesn't cause a second disk read. The asset manager doesn't destroy an asset the
instant its reference count hits zero — it schedules the destruction after
`AssetManagerOptions.KeepAliveOnZeroRefs` (one second by default), and re-acquiring the same key
before that delay elapses cancels the pending destruction and hands back the still-live asset
instead of reloading it.

> [!NOTE]
> The keep-alive window is a property of the *asset manager*, not of any one handle or card — it
> applies uniformly to every key. A portrait that stays off-screen longer than the window does get
> destroyed and reloaded on its next bind; the window only absorbs quick in-and-out scrolling, not
> a card that's gone for good. See [the asset manager](../asset-management/asset-manager.md) for
> the full acquire/release/dispose lifecycle.

## The complete card

```csharp
using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using Vecerdi.Extensions.UnityCore.AssetManagement;
using Vecerdi.Extensions.UnityCore.AssetManagement.Extensions;
using Vecerdi.Extensions.UnityCore.Async;

namespace Game.Roster;

public sealed class HeroPortraitCard : MonoBehaviour {
    [SerializeField] private Image m_PortraitImage = null!;

    private readonly AsyncHandler m_LoadHandler = new();
    private IAssetManager m_AssetManager = null!;
    private AssetHandle<Sprite>? m_PortraitHandle;

    public void Initialize(IAssetManager assetManager) {
        m_AssetManager = assetManager;
    }

    public async UniTask BindAsync(string portraitFilePath, CancellationToken cancellationToken) {
        using var scope = m_LoadHandler.Create(cancellationToken, destroyCancellationToken);

        var currentHandle = m_PortraitHandle;
        m_PortraitHandle = null;
        try {
            var newHandle = await m_AssetManager.LoadSpriteAsync(portraitFilePath, scope.Token);
            if (newHandle.UntypedAsset == null) {
                newHandle.Dispose();
                return;
            }

            m_PortraitHandle = newHandle;
            m_PortraitImage.sprite = m_PortraitHandle.Asset;
        } finally {
            currentHandle?.Dispose();
        }
    }

    public AssetHandle<Sprite> ShareHandle() {
        return m_PortraitHandle?.Clone() ?? throw new InvalidOperationException("No portrait is bound yet.");
    }

    private void OnDestroy() {
        m_PortraitHandle?.Dispose();
        m_PortraitHandle = null;
        m_LoadHandler.Cancel();
    }
}
```

## Where to go next

- [The asset manager](../asset-management/asset-manager.md) — registration options, the
  acquire/release lifecycle, and diagnostics.
- [Handles](../asset-management/handles.md) — the full `AssetHandle<T>` surface, ownership
  patterns, and equality.
- [Textures and sprites](../asset-management/textures-and-sprites.md) — `LoadTextureAsync`,
  `LoadSpriteAsync`, and `CreateSpriteAsync` in full, including the parameter tables this tutorial
  left at their defaults.
- [Debounced search](debounced-search.md) — more on the `AsyncHandler` scope used in step 4.
