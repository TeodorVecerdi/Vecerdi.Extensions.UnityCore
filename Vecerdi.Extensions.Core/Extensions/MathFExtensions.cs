namespace Vecerdi.Extensions.UnityCore.Extensions;

public static class MathFExtensions {
    extension(MathF) {
        /// <summary>
        /// Clamps a floating-point value to the range [0, 1].
        /// </summary>
        /// <param name="value">The value to be clamped.</param>
        /// <returns>The clamped value within the range [0, 1].</returns>
        public static float Clamp01(float value) {
            if (value < 0.0f)
                return 0.0f;
            return value > 1.0f ? 1.0f : value;
        }
    }
}
