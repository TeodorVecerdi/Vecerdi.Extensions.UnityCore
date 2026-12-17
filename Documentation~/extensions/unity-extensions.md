---
title: Unity extensions
description: CreateSprite makes a sprite from a whole texture, WithX to WithW replace one component of a vector, and MathF.Clamp01 clamps a float to the range 0 to 1.
order: 4
tags: [extensions, unity]
sources:
  - Vecerdi.Extensions.UnityCore/Extensions/TextureExtensions.cs
  - Vecerdi.Extensions.UnityCore/Extensions/VectorExtensions.cs
  - Vecerdi.Extensions.Core/Extensions/MathFExtensions.cs
---

# Unity extensions

This page covers three small sets of helpers: `CreateSprite` on `Texture2D`, the `With`
methods on Unity's vector types, and `MathF.Clamp01`. Use them to shorten code that builds
sprites at run time or moves objects along one axis.

They are in the `Vecerdi.Extensions.UnityCore.Extensions` namespace.

```csharp
using System;
using UnityEngine;
using UnityEngine.UI;
using Vecerdi.Extensions.UnityCore.Extensions;

public sealed class HealthBar : MonoBehaviour {
    [SerializeField] private Image m_Icon = null!;
    [SerializeField] private RectTransform m_Fill = null!;

    public void SetIcon(Texture2D texture) {
        m_Icon.sprite = texture.CreateSprite();
    }

    public void SetHealth(float current, float max) {
        var fraction = MathF.Clamp01(current / max);
        m_Fill.anchorMax = m_Fill.anchorMax.WithX(fraction);
    }
}
```

## CreateSprite

```csharp
public static Sprite CreateSprite(this Texture2D texture)
```

`CreateSprite()` calls `Sprite.Create` with these settings:

- The sprite covers the whole texture.
- The pivot is the centre, `(0.5, 0.5)`.
- There are 100 pixels per unit.
- The mesh type is `SpriteMeshType.FullRect`, with no extrusion.

It throws `NullReferenceException` if `texture` is `null`.

Each call creates a new `Sprite` object that uses the texture and does not copy it. Destroying
the sprite leaves the texture in place, so destroy both when you no longer need them. You can
use [`DestroyObject`](object-extensions.md#destroyobject) for that.

## Vector components

`WithX`, `WithY`, `WithZ` and `WithW` return a copy of a vector with one component replaced.
The vector they are called on does not change. They make it possible to set one component of a
property such as `transform.position` in a single expression:

```csharp
transform.position = transform.position.WithY(0.0f);
```

| Type | Methods |
|---|---|
| `Vector2` | `WithX(float)`, `WithY(float)` |
| `Vector3` | `WithX(float)`, `WithY(float)`, `WithZ(float)` |
| `Vector4` | `WithX(float)`, `WithY(float)`, `WithZ(float)`, `WithW(float)` |

## MathF.Clamp01

`MathF.Clamp01(float value)` returns `0.0f` if `value` is below 0, `1.0f` if it is above 1, and
`value` otherwise. It does the same as `Mathf.Clamp01` in `UnityEngine`, and is for code that
uses `System.MathF` and has no reference to the engine.

It is a static extension member on `System.MathF`, which is a C# 14 feature. Call it as
`MathF.Clamp01(x)` with the namespace above imported. It is in the `Vecerdi.Extensions.Core`
assembly. The other methods on this page are in `Vecerdi.Extensions.UnityCore`.

## See also

- [Object extensions](object-extensions.md): `OrNull`, `GetOrAddComponent` and `DestroyObject`.
- [Textures and sprites](../asset-management/textures-and-sprites.md): loading textures and
  sprites through the asset manager.
