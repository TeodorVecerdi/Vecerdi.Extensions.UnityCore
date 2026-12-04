using UnityEngine;
using Vecerdi.Extensions.UnityCore.Extensions;

namespace Vecerdi.Extensions.UnityCore.Random;

/// <summary>
/// The members of <see cref="Rand"/> that take or return engine types. <see cref="Rand"/> itself is in an assembly
/// with no engine references, so these are declared here as extension members and called the same way:
/// <c>Rand.UnitVector3</c>, <c>Rand.Rotation</c>.
/// </summary>
public static class RandUnityExtensions {
    private const float TwoPI = 6.2831853071795864f;

    extension(Rand) {
        /// <summary>
        /// Returns a random float from <paramref name="range"/>.x (inclusive) to <paramref name="range"/>.y (exclusive)
        /// </summary>
        public static float Range(Vector2 range) {
            return Rand.Range(range.x, range.y);
        }

        /// <summary>
        /// Returns a random integer from <paramref name="range"/>.x (inclusive) to <paramref name="range"/>.y (exclusive)
        /// </summary>
        public static int Range(Vector2Int range) {
            return Rand.Range(range.x, range.y);
        }

        /// <summary>
        /// Returns a random integer from <paramref name="range"/>.x (inclusive) to <paramref name="range"/>.y (inclusive)
        /// </summary>
        public static int RangeInclusive(Vector2Int range) {
            return Rand.RangeInclusive(range.x, range.y);
        }

        /// <summary>
        /// Returns a uniformly distributed random unit <see cref="Vector2"/> — a random direction on the unit circle
        /// </summary>
        public static Vector2 UnitVector2 {
            get {
                var angle = Rand.Float * TwoPI;
                return new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            }
        }

        /// <summary>
        /// Returns a uniformly distributed random unit <see cref="Vector3"/> — a random direction on the unit sphere
        /// </summary>
        public static Vector3 UnitVector3 {
            get {
                var z = 2.0f * Rand.Float - 1.0f;
                var angle = Rand.Float * TwoPI;
                var r = MathF.Sqrt(1.0f - z * z);
                return new Vector3(r * MathF.Cos(angle), r * MathF.Sin(angle), z);
            }
        }

        /// <summary>
        /// Returns a uniformly distributed random point inside the unit circle
        /// </summary>
        public static Vector2 InsideUnitCircle {
            get {
                var angle = Rand.Float * TwoPI;
                var radius = MathF.Sqrt(Rand.Float);
                return new Vector2(
                    radius * MathF.Cos(angle),
                    radius * MathF.Sin(angle)
                );
            }
        }

        /// <summary>
        /// Returns a uniformly distributed random point inside the unit circle, lifted onto the XZ plane (<c>y</c> is always 0)
        /// </summary>
        public static Vector3 InsideUnitCircleVec3 {
            get {
                var v = Rand.InsideUnitCircle;
                return new Vector3(v.x, 0.0f, v.y);
            }
        }

        /// <summary>
        /// Returns a uniformly distributed random point inside the unit sphere
        /// </summary>
        public static Vector3 InsideUnitSphere {
            get {
                var z = 2.0f * Rand.Float - 1.0f;
                var angle = Rand.Float * TwoPI;
                var directionRadius = MathF.Sqrt(1.0f - z * z);
                var volumeRadius = MathF.Cbrt(Rand.Float);

                return new Vector3(
                    volumeRadius * directionRadius * MathF.Cos(angle),
                    volumeRadius * directionRadius * MathF.Sin(angle),
                    volumeRadius * z
                );
            }
        }

        /// <summary>
        /// Returns a uniformly distributed random rotation, sampled with Shoemake's algorithm so that every
        /// orientation is equally likely
        /// </summary>
        public static Quaternion Rotation {
            get {
                float u1 = Rand.Float, u2 = Rand.Float, u3 = Rand.Float;

                var r1 = MathF.Sqrt(1.0f - u1);
                var r2 = MathF.Sqrt(u1);
                var t1 = 2.0f * MathF.PI * u2;
                var t2 = 2.0f * MathF.PI * u3;

                var x = MathF.Sin(t1) * r1;
                var y = MathF.Cos(t1) * r1;
                var z = MathF.Sin(t2) * r2;
                var w = MathF.Cos(t2) * r2;

                return new Quaternion(x, y, z, w);
            }
        }

        /// <summary>
        /// Generates a random color using an HSV range and alpha range.
        /// </summary>
        /// <param name="hueMin">Minimum hue [range 0..1]</param>
        /// <param name="hueMax">Maximum hue [range 0..1]</param>
        /// <param name="saturationMin">Minimum saturation [range 0..1]</param>
        /// <param name="saturationMax">Maximum saturation [range 0..1]</param>
        /// <param name="valueMin">Minimum value [range 0..1]</param>
        /// <param name="valueMax">Maximum value [range 0..1]</param>
        /// <param name="alphaMin">Minimum alpha [range 0..1]</param>
        /// <param name="alphaMax">Maximum alpha [range 0..1]</param>
        /// <returns>A random color with HSV and alpha values in input range</returns>
        /// <footer>This is the same implementation as <see cref="UnityEngine.Random.ColorHSV()">UnityEngine.Random.ColorHSV()</see></footer>
        public static Color ColorHSV(
            float hueMin = 0.0f, float hueMax = 1.0f, float saturationMin = 0.0f, float saturationMax = 1.0f,
            float valueMin = 0.0f, float valueMax = 1.0f, float alphaMin = 1.0f, float alphaMax = 1.0f
        ) {
            var color = Color.HSVToRGB(
                Rand.Range(MathF.Clamp01(hueMin), MathF.Clamp01(hueMax)),
                Rand.Range(MathF.Clamp01(saturationMin), MathF.Clamp01(saturationMax)),
                Rand.Range(MathF.Clamp01(valueMin), MathF.Clamp01(valueMax))
            );
            color.a = Rand.Range(MathF.Clamp01(alphaMin), MathF.Clamp01(alphaMax));
            return color;
        }
    }
}
