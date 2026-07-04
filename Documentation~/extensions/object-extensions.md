---
title: Object extensions
description: OrNull for converting Unity fake-null into real null, GetOrAddComponent, and the play-mode-aware DestroyObject.
order: 1
tags: [extensions, unity]
sources:
  - Extensions/ObjectExtensions.cs
---

# Object extensions

`ObjectExtensions` handles the messiest corner of Unity's object model: destroyed objects that
are not actually `null`. When a `UnityEngine.Object` is destroyed, the C# wrapper object keeps
existing — only the native side is gone. Unity overrides `==` so the wrapper *compares* equal to
`null`, but language features that bypass the operator (`?.`, `??`, `is null`, pattern matching)
still see a live reference. That state is commonly called **fake null**, and it is why
`destroyedComponent?.DoThing()` throws instead of skipping.

## OrNull

`OrNull<T>()` collapses fake null into real null. If the value is a `UnityEngine.Object` that
has been destroyed (checked via Odin's `SafeIsUnityNull`), it returns `null`; otherwise it
returns the value unchanged. Plain C# objects pass straight through, so it is safe to call on
anything. With a real `null` in hand, the null-conditional and null-coalescing operators work
again:

```csharp
using UnityEngine;
using Vecerdi.Extensions.UnityCore.Extensions;

m_Tooltip.OrNull()?.Hide();                       // no-op if the tooltip was destroyed
var camera = m_Override.OrNull() ?? Camera.main;  // fall back when the override is gone
```

Both `OrNull` overloads carry a JetBrains `[ContractAnnotation("null => null; notnull =>
notnull")]`, so ReSharper and Rider flow nullability through the call — a value the analyzer
knows is not (fake) null stays not-null after `OrNull`.

The second overload takes the value by `ref` — `ObjectExtensions.OrNull(ref m_Field)` — and
*writes the null back*: when the field holds a destroyed object it is set to real `null` in
place, and a `ref` to the field is returned. Use it to lazily clean up cached references so the
fake-null check runs once instead of on every read. Note it is a static method, not an extension
(C# extension methods cannot take `this ref` on a reference type).

> [!NOTE]
> Inside the package these helpers are imported via `global using static
> Vecerdi.Extensions.UnityCore.Extensions.ObjectExtensions`, so source reads `OrNull(ref x)`
> bare. Consumers can add the same global using, or just call them as regular extensions with
> `using Vecerdi.Extensions.UnityCore.Extensions;`.

## GetOrAddComponent

`GetOrAddComponent<T>()` returns the existing component of type `T` or adds one when it is
missing — the get-or-create idiom Unity never shipped. It exists on both `GameObject` and
`Component` (the latter forwards to `component.gameObject`), and it routes the lookup through
`OrNull`, so a component that exists but has been destroyed counts as missing and is replaced
with a fresh one:

```csharp
var group = gameObject.GetOrAddComponent<CanvasGroup>();
```

## DestroyObject

`DestroyObject` destroys a `UnityEngine.Object` with the correct API for the current mode:
`Object.Destroy` in play mode, `Object.DestroyImmediate` in the editor. Calling it on `null` or
a fake-null object is a no-op, so teardown code doesn't need its own guard:

```csharp
m_PreviewSprite.DestroyObject();
m_PreviewSprite = null;
```

The optional `allowDestroyingAssets` parameter (default `false`) is passed through to
`DestroyImmediate`; leave it `false` unless you genuinely mean to destroy a persistent asset
from editor code.

## See also

- [Unity extensions](unity-extensions.md) — the other Unity-type helpers: sprites and vectors.
