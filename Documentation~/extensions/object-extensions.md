---
title: Object extensions
description: OrNull turns a destroyed Unity object into null, GetOrAddComponent gets or adds a component, and DestroyObject destroys an object in play mode or edit mode.
order: 1
tags: [extensions, unity]
sources:
  - Vecerdi.Extensions.UnityCore/Extensions/ObjectExtensions.cs
---

# Object extensions

`ObjectExtensions` has three helpers for `UnityEngine.Object`. `OrNull` makes the `?.` and `??`
operators work with objects that may have been destroyed. `GetOrAddComponent` returns a
component and adds it first if it is missing. `DestroyObject` destroys an object with the call
that fits the current mode.

They are in the `Vecerdi.Extensions.UnityCore.Extensions` namespace.

```csharp
using UnityEngine;
using Vecerdi.Extensions.UnityCore.Extensions;

public sealed class HealthBar : MonoBehaviour {
    [SerializeField] private Health? m_Target;
    private CanvasGroup m_Group = null!;
    private Texture2D? m_Gradient;

    private void Awake() {
        m_Group = gameObject.GetOrAddComponent<CanvasGroup>();
        m_Gradient = new Texture2D(64, 1);
    }

    private void Update() {
        // 0 when the target was never assigned or has been destroyed.
        m_Group.alpha = m_Target.OrNull()?.Fraction ?? 0.0f;
    }

    private void OnDestroy() {
        m_Gradient.DestroyObject();
    }
}
```

`Health` stands for any component of your own with a `Fraction` property.

## OrNull

When a Unity object is destroyed, its C# object stays alive. Unity's `==` operator reports such
an object as equal to `null`, but `?.`, `??` and `is null` do not use that operator and treat
the object as present.

`OrNull()` returns `null` if the value is a `UnityEngine.Object` that Unity's `==` reports as
`null`, and the value itself otherwise. The result is safe to use with `?.` and `??`:

```csharp
m_Target.OrNull()?.Heal(10.0f);                    // does nothing if the target is gone
var camera = m_OverrideCamera.OrNull() ?? Camera.main;
```

If the project uses Microsoft.Unity.Analyzers, its warnings about `?.`, `??` and `is null` on a
Unity object are suppressed on the result of `OrNull()`. See [Analyzers](../editor/analyzers.md).

`OrNull` accepts any reference type, so it also works on a variable typed as an interface or as
`object` that may hold a Unity object. A value that is not a `UnityEngine.Object` is returned
as it is.

| Member | Description |
|---|---|
| `OrNull<T>(this T? obj)` | Returns `null` if `obj` is `null` or a destroyed Unity object, and `obj` otherwise |
| `OrNull<T>(ref T? obj)` | Sets the variable to `null` if it holds a destroyed Unity object, and returns a reference to the variable |

The `ref` overload is a static method and is called as `ObjectExtensions.OrNull(ref m_Target)`.
Use it on a field that caches a reference, so that the field stops holding the destroyed object:

```csharp
if (ObjectExtensions.OrNull(ref m_Target) is null) {
    m_Target = FindAnyObjectByType<Health>();
}
```

Both overloads have a JetBrains `[ContractAnnotation]` that tells Rider and ReSharper a value
known to be non-null gives a non-null result.

## GetOrAddComponent

`GetOrAddComponent<T>()` returns the component of type `T` on a game object, and adds one if
there is none. `T` has to derive from `Component`.

| Member | Description |
|---|---|
| `GetOrAddComponent<T>(this GameObject gameObject)` | Returns the `T` on `gameObject`, adding it if it is missing |
| `GetOrAddComponent<T>(this Component component)` | Does the same on `component.gameObject` |

Neither overload checks its argument for `null`.

## DestroyObject

`DestroyObject()` destroys any `UnityEngine.Object`. It calls `Object.Destroy` when
`Application.isPlaying` is `true` and `Object.DestroyImmediate` otherwise, so the same code
works in play mode, in a player, and in edit mode. It does nothing if the object is `null` or
already destroyed.

```csharp
public static void DestroyObject(this Object? obj, bool allowDestroyingAssets = false)
```

`allowDestroyingAssets` is passed to `Object.DestroyImmediate` and has no effect in play mode.
Leave it `false` unless the object is an asset that you intend to delete from the project.

> [!NOTE]
> In play mode the object is destroyed at the end of the frame, as with `Object.Destroy`. Until
> then it is still usable and `OrNull()` still returns it.

## See also

- [Unity extensions](unity-extensions.md): creating a sprite from a texture, and replacing one
  component of a vector.
- [Collection extensions](../collections/collection-extensions.md): extension methods for
  lists, sequences and hash sets.
