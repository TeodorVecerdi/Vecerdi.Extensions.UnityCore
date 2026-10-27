using JetBrains.Annotations;
using UnityEngine;

namespace Vecerdi.Extensions.UnityCore.Extensions;

public static class ObjectExtensions {
    [ContractAnnotation("null => null; notnull => notnull")]
    public static T? OrNull<T>(this T? obj) where T : class {
        if (obj is Object unityObj)
            return unityObj == null ? null : obj;
        return obj;
    }

    [ContractAnnotation("null => null; notnull => notnull")]
    public static ref T? OrNull<T>(ref T? obj) where T : class {
        if (obj is Object unityObj && unityObj == null) {
            obj = null;
        }

        return ref obj;
    }

    public static T GetOrAddComponent<T>(this GameObject gameObject) where T : Component {
        return gameObject.GetComponent<T>().OrNull() ?? gameObject.AddComponent<T>();
    }

    public static T GetOrAddComponent<T>(this Component component) where T : Component {
        return component.gameObject.GetOrAddComponent<T>();
    }

    public static void DestroyObject(this Object? obj, bool allowDestroyingAssets = false) {
        if (obj == null) {
            return;
        }

        if (Application.isPlaying) {
            Object.Destroy(obj);
        } else {
            Object.DestroyImmediate(obj, allowDestroyingAssets);
        }
    }
}
