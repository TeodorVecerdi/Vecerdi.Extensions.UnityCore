---
title: Unity extensions
description: CreateSprite for wrapping a Texture2D in a sprite, and the WithX/WithY/WithZ/WithW component setters for vectors.
order: 4
tags: [extensions, unity]
sources:
  - Extensions/TextureExtensions.cs
  - Extensions/VectorExtensions.cs
---

# Unity extensions

Two small helper classes round out the extensions area with conveniences for Unity's own types:
`TextureExtensions` for sprite creation and `VectorExtensions` for single-component vector
edits.

```csharp
using UnityEngine;
using Vecerdi.Extensions.UnityCore.Extensions;
```

## CreateSprite

`CreateSprite()` wraps a `Texture2D` in a `Sprite` covering the full texture, with the settings
you almost always want for runtime-loaded images: a centered pivot (`0.5, 0.5`), 100 pixels per
unit, and `SpriteMeshType.FullRect` (a simple quad, skipping tight-mesh generation):

```csharp
var sprite = downloadedTexture.CreateSprite();
m_PosterImage.sprite = sprite;
```

The sprite references the texture rather than copying it; destroy both when you are done (see
[`DestroyObject`](object-extensions.md)).

## Vector component setters

Unity's vectors are structs, so changing one component of a property normally takes three lines:
read, mutate, write back. `WithX`, `WithY`, `WithZ`, and `WithW` return a copy with a single
component replaced, which collapses that into an expression:

```csharp
transform.position = transform.position.WithY(0f);        // snap to ground plane
rect.anchoredPosition = rect.anchoredPosition.WithX(16f);
```

The full set: `WithX`/`WithY` on `Vector2`, `WithX`/`WithY`/`WithZ` on `Vector3`, and
`WithX`/`WithY`/`WithZ`/`WithW` on `Vector4`. Each returns a new vector; the original is
untouched.

## See also

- [Object extensions](object-extensions.md) — `OrNull`, `GetOrAddComponent`, and
  `DestroyObject`.
