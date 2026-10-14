using UnityEngine;

namespace Vecerdi.Extensions.UnityCore.Extensions;

public static class VectorExtensions {
    public static Vector2 WithX(this Vector2 vector, float x) => new(x, vector.y);
    public static Vector2 WithY(this Vector2 vector, float y) => new(vector.x, y);

    public static Vector3 WithX(this Vector3 vector, float x) => new(x, vector.y, vector.z);
    public static Vector3 WithY(this Vector3 vector, float y) => new(vector.x, y, vector.z);
    public static Vector3 WithZ(this Vector3 vector, float z) => new(vector.x, vector.y, z);

    public static Vector4 WithX(this Vector4 vector, float x) => new(x, vector.y, vector.z, vector.w);
    public static Vector4 WithY(this Vector4 vector, float y) => new(vector.x, y, vector.z, vector.w);
    public static Vector4 WithZ(this Vector4 vector, float z) => new(vector.x, vector.y, z, vector.w);
    public static Vector4 WithW(this Vector4 vector, float w) => new(vector.x, vector.y, vector.z, w);
}
