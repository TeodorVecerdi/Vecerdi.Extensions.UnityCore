using UnityEngine;
using Vecerdi.Extensions.UnityCore.Extensions;

namespace Vecerdi.Extensions.UnityCore.Random {
    public static class Rand {
        private const float TwoPI = 6.2831853071795864f;

        private static IRandomProvider s_RandomProvider = new DefaultRandomProvider {
            Seed = unchecked(((ulong)(uint)Guid.NewGuid().GetHashCode() << 32) | (uint)Guid.NewGuid().GetHashCode()),
        };
        private static readonly Stack<RandState> s_StateStack = new();
        private static ulong s_Iterations;

        /// <summary>
        /// A snapshot of the generator state: the provider <see cref="IRandomProvider.Seed"/> and the draw counter.
        /// </summary>
        private readonly record struct RandState(ulong Seed, ulong Iterations);

        /// <summary>
        /// The provider that backs all random generation. Assigning a new provider preserves the current
        /// <see cref="IRandomProvider.Seed"/> and resets the iteration counter to zero.
        /// </summary>
        public static IRandomProvider RandomProvider {
            get => s_RandomProvider;
            set {
                var currentSeed = s_RandomProvider.Seed;
                s_RandomProvider = value;
                s_RandomProvider.Seed = currentSeed;
                s_Iterations = 0;
            }
        }

        /// <summary>
        /// Saves the current state (seed and iteration counter) onto an internal stack. Use <see cref="PopState"/> to restore it.
        /// </summary>
        public static void PushState() {
            s_StateStack.Push(new RandState(s_RandomProvider.Seed, s_Iterations));
        }

        /// <summary>
        /// Replaces the current seed with <paramref name="replacementSeed"/>. Use <see cref="PopState"/> to undo this operation and retrieve the original state
        /// </summary>
        public static void PushState(long replacementSeed) {
            PushState();

            s_RandomProvider.Seed = unchecked((ulong)replacementSeed);
            s_Iterations = 0UL;
        }

        /// <summary>
        /// Restores the most recently pushed state. Logs an error (does not throw) if no state has been pushed.
        /// </summary>
        public static void PopState() {
            if (s_StateStack.Count == 0) {
                Debug.LogError("State stack is empty when trying to call PopState");
                return;
            }

            var state = s_StateStack.Pop();
            s_RandomProvider.Seed = state.Seed;
            s_Iterations = state.Iterations;
        }

        /// <summary>
        /// Replaces the current seed with <paramref name="replacementSeed"/>.<br/>
        /// Invoking <see cref="IDisposable.Dispose"/> on the returned object will undo this operation and
        /// revert to the previous state.
        /// </summary>
        /// <returns>An instance of <see cref="IDisposable"/> that will revert the state when disposed</returns>
        public static IDisposable StateScope(long replacementSeed) {
            PushState(replacementSeed);
            return new PopStateScope();
        }

        /// <summary>
        /// Returns a random float in <c>[0, 1)</c> (0 inclusive, 1 exclusive)
        /// </summary>
        public static float Float => ToFloat32(NextWord());

        /// <summary>
        /// Returns a random double in <c>[0, 1)</c> (0 inclusive, 1 exclusive)
        /// </summary>
        public static double Double => ToFloat64(NextWord());

        /// <summary>
        /// Returns a random <see cref="int"/> across its full range (including negative values)
        /// </summary>
        public static int Int => unchecked((int)UInt);

        /// <summary>
        /// Returns a random <see cref="uint"/> across its full range
        /// </summary>
        public static uint UInt => (uint)(NextWord() >> 32);

        /// <summary>
        /// Returns a random <see cref="long"/> across its full range, from a single 64-bit draw
        /// </summary>
        public static long Long => unchecked((long)NextWord());

        /// <summary>
        /// Returns a random <see cref="ulong"/> across its full range, from a single 64-bit draw
        /// </summary>
        public static ulong ULong => NextWord();

        /// <summary>
        /// Returns a random bool
        /// </summary>
        public static bool Bool => Double < 0.5;

        /// <summary>
        /// Returns a random sign. (Either 1 or -1)
        /// </summary>
        public static int Sign => Bool ? 1 : -1;

        /// <summary>
        /// Returns true if a random chance occurs, false otherwise
        /// </summary>
        /// <param name="chance">The chance (between 0 and 1)</param>
        /// <returns>true if a random chance occurs, false otherwise</returns>
        public static bool Chance(float chance) {
            if (chance <= 0.0)
                return false;
            if (chance >= 1.0)
                return true;
            return Double < chance;
        }

        /// <summary>
        /// Returns an array of <paramref name="count"/> random bytes
        /// </summary>
        /// <param name="count">The number of bytes to generate</param>
        /// <returns>An array of <paramref name="count"/> random bytes</returns>
        public static byte[] Bytes(int count) {
            var buffer = new byte[count];
            for (var i = 0; i < buffer.Length; i++) {
                buffer[i] = (byte)UInt;
            }

            return buffer;
        }

        /// <summary>
        /// Shuffles <paramref name="list"/> in place using the Fisher–Yates algorithm
        /// </summary>
        public static void Shuffle<T>(IList<T> list) {
            var n = list.Count;
            while (n > 1) {
                n--;
                var k = Range(n + 1);
                (list[k], list[n]) = (list[n], list[k]);
            }
        }

        /// <summary>
        /// Returns a random element from the given <see cref="IList{T}"/>
        /// </summary>
        public static T ListItem<T>(IList<T> list) {
            return list[Range(0, list.Count)];
        }

        /// <summary>
        /// Returns either <paramref name="a"/> or <paramref name="b"/> randomly.
        /// </summary>
        public static T Element<T>(T a, T b) {
            if (Bool)
                return a;
            return b;
        }

        /// <summary>
        /// Returns either <paramref name="a"/>, <paramref name="b"/>, or <paramref name="c"/> randomly.
        /// </summary>
        public static T Element<T>(T a, T b, T c) {
            var num = Double;
            if (num < 1.0 / 3.0)
                return a;
            if (num < 2.0 / 3.0)
                return b;
            return c;
        }

        /// <summary>
        /// Returns either <paramref name="a"/>, <paramref name="b"/>, <paramref name="c"/>, or <paramref name="d"/> randomly.
        /// </summary>
        public static T Element<T>(T a, T b, T c, T d) {
            var num = Double;
            if (num < 0.25)
                return a;
            if (num < 0.5)
                return b;
            if (num < 0.75)
                return c;
            return d;
        }

        /// <summary>
        /// Returns either <paramref name="a"/>, <paramref name="b"/>, <paramref name="c"/>, <paramref name="d"/>, or <paramref name="e"/> randomly.
        /// </summary>
        public static T Element<T>(T a, T b, T c, T d, T e) {
            var num = Double;
            if (num < 0.2)
                return a;
            if (num < 0.4)
                return b;
            if (num < 0.6)
                return c;
            if (num < 0.8)
                return d;
            return e;
        }

        /// <summary>
        /// Returns either <paramref name="a"/>, <paramref name="b"/>, <paramref name="c"/>, <paramref name="d"/>, <paramref name="e"/>, or <paramref name="f"/> randomly.
        /// </summary>
        public static T Element<T>(T a, T b, T c, T d, T e, T f) {
            var num = Double;
            if (num < 1.0 / 6.0)
                return a;
            if (num < 2.0 / 6.0)
                return b;
            if (num < 3.0 / 6.0)
                return c;
            if (num < 4.0 / 6.0)
                return d;
            if (num < 5.0 / 6.0)
                return e;
            return f;
        }

        /// <summary>
        /// Returns a random element from <paramref name="items"/>
        /// </summary>
        public static T Element<T>(params T[] items) {
            return items[Range(0, items.Length)];
        }

        /// <summary>
        /// Returns a random integer from <paramref name="min"/> (inclusive) to <paramref name="max"/> (exclusive)
        /// </summary>
        /// <param name="min">Minimum range (inclusive)</param>
        /// <param name="max">Maximum range (exclusive)</param>
        /// <returns>A random integer from <paramref name="min"/> (inclusive) to <paramref name="max"/> (exclusive)</returns>
        /// <remarks>Uniformly distributed with no modulo bias (uses rejection sampling), and handles the full <see cref="int"/> range without overflow.</remarks>
        public static int Range(int min, int max) {
            if (max <= min)
                return min;
            var range = (uint)((long)max - min);
            return (int)(min + NextBoundedUInt32(range));
        }

        /// <summary>
        /// Returns a random integer from 0 (inclusive) to <paramref name="max"/> (exclusive)
        /// </summary>
        /// <param name="max">Maximum range (exclusive)</param>
        /// <returns>A random integer from 0 (inclusive) to <paramref name="max"/> (exclusive)</returns>
        public static int Range(int max) {
            return Range(0, max);
        }

        /// <summary>
        /// Returns a random float from <paramref name="min"/> (inclusive) to <paramref name="max"/> (exclusive)
        /// </summary>
        /// <param name="min">Minimum range (inclusive)</param>
        /// <param name="max">Maximum range (exclusive)</param>
        /// <returns>A random float from <paramref name="min"/> (inclusive) to <paramref name="max"/> (exclusive)</returns>
        public static float Range(float min, float max) {
            if (max <= (double)min)
                return min;
            return Float * (max - min) + min;
        }

        /// <summary>
        /// Returns a random float from 0 (inclusive) to <paramref name="max"/> (exclusive)
        /// </summary>
        /// <param name="max">Maximum range (exclusive)</param>
        /// <returns>A random float from 0 (inclusive) to <paramref name="max"/> (exclusive)</returns>
        public static float Range(float max) {
            return Range(0.0f, max);
        }

        /// <summary>
        /// Returns a random float from <paramref name="range"/>.x (inclusive) to <paramref name="range"/>.y (exclusive)
        /// </summary>
        public static float Range(Vector2 range) {
            return Range(range.x, range.y);
        }

        /// <summary>
        /// Returns a random integer from <paramref name="range"/>.x (inclusive) to <paramref name="range"/>.y (exclusive)
        /// </summary>
        public static int Range(Vector2Int range) {
            return Range(range.x, range.y);
        }

        /// <summary>
        /// Returns a random integer from <paramref name="min"/> (inclusive) to <paramref name="max"/> (inclusive)
        /// </summary>
        /// <param name="min">Minimum range (inclusive)</param>
        /// <param name="max">Maximum range (inclusive)</param>
        /// <returns>A random integer from <paramref name="min"/> (inclusive) to <paramref name="max"/> (inclusive)</returns>
        public static int RangeInclusive(int min, int max) {
            if (max <= min)
                return min;
            var count = (long)max - min + 1L;
            if (count > uint.MaxValue)
                return (int)(min + UInt); // full [int.MinValue, int.MaxValue] span: every uint offset is valid
            return (int)(min + NextBoundedUInt32((uint)count));
        }

        /// <summary>
        /// Returns a random integer from <paramref name="range"/>.x (inclusive) to <paramref name="range"/>.y (inclusive)
        /// </summary>
        public static int RangeInclusive(Vector2Int range) {
            return RangeInclusive(range.x, range.y);
        }

        /// <summary>
        /// Returns a sample from the standard normal distribution (mean 0, standard deviation 1) using the Box–Muller transform
        /// </summary>
        public static float Gaussian() {
            var u1 = 1.0f - Float;
            var u2 = Float;

            var logTerm = MathF.Log(u1);
            var magnitude = MathF.Sqrt(-2.0f * logTerm);
            var angle = TwoPI * u2;

            return magnitude * MathF.Sin(angle);
        }

        /// <summary>
        /// Returns a sample from a normal distribution centered on <paramref name="centerX"/> and scaled by <paramref name="widthFactor"/>
        /// </summary>
        /// <param name="centerX">The mean of the distribution</param>
        /// <param name="widthFactor">The standard deviation (scale) applied to the sample</param>
        public static float Gaussian(float centerX, float widthFactor) {
            return Gaussian() * widthFactor + centerX;
        }

        /// <summary>
        /// Returns a sample from a normal distribution centered on <paramref name="centerX"/> that uses a different
        /// width on each side of the center, producing a skewed distribution
        /// </summary>
        /// <param name="centerX">The mean of the distribution</param>
        /// <param name="lowerWidthFactor">The standard deviation applied to samples below <paramref name="centerX"/></param>
        /// <param name="upperWidthFactor">The standard deviation applied to samples above <paramref name="centerX"/></param>
        public static float GaussianAsymmetric(float centerX = 0.0f, float lowerWidthFactor = 1.0f, float upperWidthFactor = 1.0f) {
            var num = Gaussian();
            if (num <= 0.0f)
                return num * lowerWidthFactor + centerX;
            return num * upperWidthFactor + centerX;
        }

        /// <summary>
        /// Returns a uniformly distributed random unit <see cref="Vector2"/> — a random direction on the unit circle
        /// </summary>
        public static Vector2 UnitVector2 {
            get {
                var angle = Float * TwoPI;
                return new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            }
        }

        /// <summary>
        /// Returns a uniformly distributed random unit <see cref="Vector3"/> — a random direction on the unit sphere
        /// </summary>
        public static Vector3 UnitVector3 {
            get {
                var z = 2.0f * Float - 1.0f;
                var angle = Float * TwoPI;
                var r = MathF.Sqrt(1.0f - z * z);
                return new Vector3(r * MathF.Cos(angle), r * MathF.Sin(angle), z);
            }
        }

        /// <summary>
        /// Returns a uniformly distributed random point inside the unit circle
        /// </summary>
        public static Vector2 InsideUnitCircle {
            get {
                var angle = Float * TwoPI;
                var radius = MathF.Sqrt(Float);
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
                var v = InsideUnitCircle;
                return new Vector3(v.x, 0.0f, v.y);
            }
        }

        /// <summary>
        /// Returns a uniformly distributed random point inside the unit sphere
        /// </summary>
        public static Vector3 InsideUnitSphere {
            get {
                var z = 2.0f * Float - 1.0f;
                var angle = Float * TwoPI;
                var directionRadius = MathF.Sqrt(1.0f - z * z);
                var volumeRadius = MathF.Cbrt(Float);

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
                float u1 = Float, u2 = Float, u3 = Float;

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
                Range(MathF.Clamp01(hueMin), MathF.Clamp01(hueMax)),
                Range(MathF.Clamp01(saturationMin), MathF.Clamp01(saturationMax)),
                Range(MathF.Clamp01(valueMin), MathF.Clamp01(valueMax))
            );
            color.a = Range(MathF.Clamp01(alphaMin), MathF.Clamp01(alphaMax));
            return color;
        }

        /// <summary>
        /// Returns a random integer in from <paramref name="min"/> (inclusive) to <paramref name="max"/> (exclusive) using <paramref name="seed"/> as a seed
        /// </summary>
        /// <param name="min">Minimum range (inclusive)</param>
        /// <param name="max">Maximum range (exclusive)</param>
        /// <param name="seed">Custom seed</param>
        /// <returns>A random integer in from <paramref name="min"/> (inclusive) to <paramref name="max"/> (exclusive) using <paramref name="seed"/> as a seed</returns>
        public static int RangeSeeded(int min, int max, long seed) {
            PushState(seed);
            var num = Range(min, max);
            PopState();
            return num;
        }

        /// <summary>
        /// Returns a random float from <paramref name="min"/> (inclusive) to <paramref name="max"/> (exclusive) using <paramref name="seed"/> as a seed
        /// </summary>
        /// <param name="min">Minimum range (inclusive)</param>
        /// <param name="max">Maximum range (exclusive)</param>
        /// <param name="seed">Custom seed</param>
        /// <returns>A random float from <paramref name="min"/> (inclusive) to <paramref name="max"/> (exclusive) using <paramref name="seed"/> as a seed</returns>
        public static float RangeSeeded(float min, float max, long seed) {
            PushState(seed);
            var num = Range(min, max);
            PopState();
            return num;
        }

        /// <summary>
        /// Returns a random integer in from <paramref name="min"/> (inclusive) to <paramref name="max"/> (inclusive) using <paramref name="seed"/> as a seed
        /// </summary>
        /// <param name="min">Minimum range (inclusive)</param>
        /// <param name="max">Maximum range (inclusive)</param>
        /// <param name="seed">Custom seed</param>
        /// <returns>A random integer in from <paramref name="min"/> (inclusive) to <paramref name="max"/> (inclusive) using <paramref name="seed"/> as a seed</returns>
        public static int RangeInclusiveSeeded(int min, int max, long seed) {
            PushState(seed);
            var num = RangeInclusive(min, max);
            PopState();
            return num;
        }

        /// <summary>
        /// Returns a random float in <c>[0, 1)</c> (0 inclusive, 1 exclusive) using <paramref name="seed"/> as a seed
        /// </summary>
        /// <param name="seed">Custom seed</param>
        /// <returns>A random float in <c>[0, 1)</c> using <paramref name="seed"/> as a seed</returns>
        public static float FloatSeeded(long seed) {
            PushState(seed);
            var num = Float;
            PopState();
            return num;
        }

        /// <summary>
        /// Returns true if a random chance occurs using <paramref name="seed"/> as a seed, false otherwise
        /// </summary>
        /// <param name="chance">The chance (between 0 and 1)</param>
        /// <param name="seed">Custom seed</param>
        /// <returns>true if a random chance occurs using <paramref name="seed"/> as a seed, false otherwise</returns>
        public static bool ChanceSeeded(float chance, long seed) {
            PushState(seed);
            var flag = Chance(chance);
            PopState();
            return flag;
        }

        /// <summary>
        /// Returns an array of <paramref name="count"/> random bytes using <paramref name="seed"/> as a seed
        /// </summary>
        /// <param name="count">The number of bytes to generate</param>
        /// <param name="seed">Custom seed</param>
        /// <returns>An array of <paramref name="count"/> random bytes</returns>
        public static byte[] BytesSeeded(int count, long seed) {
            PushState(seed);
            var bytes = Bytes(count);
            PopState();
            return bytes;
        }

        /// <summary>
        /// Advances the shared iteration counter and returns the next raw 64-bit word from the provider.
        /// </summary>
        private static ulong NextWord() => s_RandomProvider.GetUInt64(s_Iterations++);

        /// <summary>
        /// Maps a raw 64-bit word to a float in <c>[0, 1)</c> using its top 24 bits (float's mantissa width).
        /// </summary>
        private static float ToFloat32(ulong word) => (word >> 40) * (1.0f / (1u << 24));

        /// <summary>
        /// Maps a raw 64-bit word to a double in <c>[0, 1)</c> using its top 53 bits (double's mantissa width).
        /// </summary>
        private static double ToFloat64(ulong word) => (word >> 11) * (1.0 / (1ul << 53));

        /// <summary>
        /// Returns a uniformly distributed <see cref="uint"/> in <c>[0, <paramref name="range"/>)</c> using Lemire's
        /// method: a single multiply in the common path, with rejection only for the rare biased tail.
        /// </summary>
        private static uint NextBoundedUInt32(uint range) {
            var product = (ulong)range * UInt;
            var low = (uint)product;

            if (low < range) {
                var threshold = unchecked(0u - range) % range;
                while (low < threshold) {
                    product = (ulong)range * UInt;
                    low = (uint)product;
                }
            }

            return (uint)(product >> 32);
        }

        private sealed class DefaultRandomProvider : IRandomProvider {
            private ulong m_MixedSeed;

            // ReSharper disable once MemberHidesStaticFromOuterClass
            public required ulong Seed {
                get;
                set {
                    field = value;
                    // Pre-mix the seed once (not per draw) so structured/nearby seeds — e.g. procedural coordinates or
                    // sequential level indices — map to well-separated starting offsets instead of adjacent ones.
                    m_MixedSeed = Mix64(value);
                }
            }

            /// <inheritdoc />
            public ulong GetUInt64(ulong index) {
                // SplitMix64 over a Weyl sequence: index*golden walks the sequence from the pre-mixed seed offset.
                // The +1 keeps the first draw of seed 0 off SplitMix64's fixed point (Mix64(0) == 0). Modular by design.
                return Mix64(unchecked(m_MixedSeed + (index + 1UL) * 0x9E3779B97F4A7C15UL));
            }

            private static ulong Mix64(ulong x) {
                unchecked {
                    x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9UL;
                    x = (x ^ (x >> 27)) * 0x94D049BB133111EBUL;
                    return x ^ (x >> 31);
                }
            }
        }

        private sealed class PopStateScope : IDisposable {
            private bool m_Disposed;

            public void Dispose() {
                if (m_Disposed) {
                    return;
                }

                m_Disposed = true;
                PopState();
            }
        }
    }
}
