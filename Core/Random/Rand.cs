using System.Runtime.CompilerServices;

namespace Vecerdi.Extensions.UnityCore.Random;

public static class Rand {
    private const float TwoPI = 6.2831853071795864f;

    private static IRandomProvider s_RandomProvider = new Xoshiro256PlusPlus(GenerateNondeterministicSeed());
    private static readonly Stack<RandomState> s_StateStack = new();

    /// <summary>
    /// The generator that backs all random draws. Assigning a new provider replaces the stream wholesale —
    /// seed the provider beforehand if determinism matters.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Thrown when pushed states are outstanding (an unbalanced <see cref="PushState()"/>, or inside a
    /// <see cref="StateScope"/>). Replacing the stream mid-scope would leave a snapshot the new provider
    /// cannot restore, so the swap is rejected up front.
    /// </exception>
    public static IRandomProvider RandomProvider {
        get => s_RandomProvider;
        set {
            if (s_StateStack.Count > 0)
                throw new InvalidOperationException($"Cannot change RandomProvider while {s_StateStack.Count} pushed state(s) are outstanding; pop them (or exit the StateScope) first.");
            s_RandomProvider = value ?? throw new ArgumentNullException(nameof(value));
        }
    }

    /// <summary>
    /// Re-seeds the current provider. The same seed reproduces the same subsequent sequence.
    /// </summary>
    public static void Reseed(long seed) => s_RandomProvider.Seed(unchecked((ulong)seed));

    /// <summary>
    /// Saves the current generator state onto an internal stack. Use <see cref="PopState"/> to restore it.
    /// </summary>
    public static void PushState() {
        s_StateStack.Push(s_RandomProvider.GetState());
    }

    /// <summary>
    /// Saves the current state, then re-seeds the generator with <paramref name="replacementSeed"/>. Use
    /// <see cref="PopState"/> to undo this operation and retrieve the original state.
    /// </summary>
    public static void PushState(long replacementSeed) {
        PushState();
        s_RandomProvider.Seed(unchecked((ulong)replacementSeed));
    }

    /// <summary>
    /// Restores the most recently pushed state.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Thrown when no state has been pushed: the pushes and pops are unbalanced. Disposing a <see cref="StateScope"/>
    /// pops too, so a stray <see cref="PopState"/> inside a scope makes the scope's disposal throw, and if an exception
    /// is already unwinding through that <c>using</c>, this one replaces it.
    /// </exception>
    public static void PopState() {
        if (s_StateStack.Count == 0) {
            throw new InvalidOperationException("Rand.PopState was called with no pushed state: PushState/PopState calls are unbalanced.");
        }

        s_RandomProvider.RestoreState(s_StateStack.Pop());
    }

    /// <summary>
    /// Saves the current state, then re-seeds the generator with <paramref name="replacementSeed"/>.<br/>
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
    public static float Float => NextFloat(ref s_RandomProvider);

    /// <summary>
    /// Returns a random double in <c>[0, 1)</c> (0 inclusive, 1 exclusive)
    /// </summary>
    public static double Double => NextDouble(ref s_RandomProvider);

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
    public static bool Chance(float chance) => NextChance(ref s_RandomProvider, chance);

    /// <summary>
    /// Returns an array of <paramref name="count"/> random bytes
    /// </summary>
    /// <param name="count">The number of bytes to generate</param>
    /// <returns>An array of <paramref name="count"/> random bytes</returns>
    public static byte[] Bytes(int count) => NextBytes(ref s_RandomProvider, count);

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
    /// <exception cref="ArgumentException"><paramref name="list"/> is empty.</exception>
    public static T ListItem<T>(IList<T> list) {
        ArgumentNullException.ThrowIfNull(list);
        if (list.Count == 0)
            throw new ArgumentException("Cannot pick an item from an empty list.", nameof(list));
        return list[Range(0, list.Count)];
    }

    /// <summary>
    /// Returns a random element from the given <see cref="IReadOnlyList{T}"/>
    /// </summary>
    /// <exception cref="ArgumentException"><paramref name="list"/> is empty.</exception>
    [OverloadResolutionPriority(1)]
    public static T ListItem<T>(IReadOnlyList<T> list) {
        ArgumentNullException.ThrowIfNull(list);
        if (list.Count == 0)
            throw new ArgumentException("Cannot pick an item from an empty list.", nameof(list));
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
    /// <exception cref="ArgumentException"><paramref name="items"/> is empty.</exception>
    public static T Element<T>(params T[] items) {
        ArgumentNullException.ThrowIfNull(items);
        if (items.Length == 0)
            throw new ArgumentException("Cannot pick an element when none are given.", nameof(items));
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
        return NextRange(ref s_RandomProvider, min, max);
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
        return NextRangeFloat(ref s_RandomProvider, min, max);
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
    /// Returns a random integer from <paramref name="min"/> (inclusive) to <paramref name="max"/> (inclusive)
    /// </summary>
    /// <param name="min">Minimum range (inclusive)</param>
    /// <param name="max">Maximum range (inclusive)</param>
    /// <returns>A random integer from <paramref name="min"/> (inclusive) to <paramref name="max"/> (inclusive)</returns>
    public static int RangeInclusive(int min, int max) {
        return NextRangeInclusive(ref s_RandomProvider, min, max);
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
    /// Returns a random integer in from <paramref name="min"/> (inclusive) to <paramref name="max"/> (exclusive) using <paramref name="seed"/> as a seed
    /// </summary>
    /// <param name="min">Minimum range (inclusive)</param>
    /// <param name="max">Maximum range (exclusive)</param>
    /// <param name="seed">Custom seed</param>
    /// <returns>A random integer in from <paramref name="min"/> (inclusive) to <paramref name="max"/> (exclusive) using <paramref name="seed"/> as a seed</returns>
    /// <remarks>Pure and reentrant: draws from a local generator seeded with <paramref name="seed"/> and does not touch the shared stream.</remarks>
    public static int RangeSeeded(int min, int max, long seed) {
        var rng = new SplitMix64(unchecked((ulong)seed));
        return NextRange(ref rng, min, max);
    }

    /// <summary>
    /// Returns a random float from <paramref name="min"/> (inclusive) to <paramref name="max"/> (exclusive) using <paramref name="seed"/> as a seed
    /// </summary>
    /// <param name="min">Minimum range (inclusive)</param>
    /// <param name="max">Maximum range (exclusive)</param>
    /// <param name="seed">Custom seed</param>
    /// <returns>A random float from <paramref name="min"/> (inclusive) to <paramref name="max"/> (exclusive) using <paramref name="seed"/> as a seed</returns>
    public static float RangeSeeded(float min, float max, long seed) {
        var rng = new SplitMix64(unchecked((ulong)seed));
        return NextRangeFloat(ref rng, min, max);
    }

    /// <summary>
    /// Returns a random integer in from <paramref name="min"/> (inclusive) to <paramref name="max"/> (inclusive) using <paramref name="seed"/> as a seed
    /// </summary>
    /// <param name="min">Minimum range (inclusive)</param>
    /// <param name="max">Maximum range (inclusive)</param>
    /// <param name="seed">Custom seed</param>
    /// <returns>A random integer in from <paramref name="min"/> (inclusive) to <paramref name="max"/> (inclusive) using <paramref name="seed"/> as a seed</returns>
    public static int RangeInclusiveSeeded(int min, int max, long seed) {
        var rng = new SplitMix64(unchecked((ulong)seed));
        return NextRangeInclusive(ref rng, min, max);
    }

    /// <summary>
    /// Returns a random float in <c>[0, 1)</c> (0 inclusive, 1 exclusive) using <paramref name="seed"/> as a seed
    /// </summary>
    /// <param name="seed">Custom seed</param>
    /// <returns>A random float in <c>[0, 1)</c> using <paramref name="seed"/> as a seed</returns>
    public static float FloatSeeded(long seed) {
        var rng = new SplitMix64(unchecked((ulong)seed));
        return NextFloat(ref rng);
    }

    /// <summary>
    /// Returns true if a random chance occurs using <paramref name="seed"/> as a seed, false otherwise
    /// </summary>
    /// <param name="chance">The chance (between 0 and 1)</param>
    /// <param name="seed">Custom seed</param>
    /// <returns>true if a random chance occurs using <paramref name="seed"/> as a seed, false otherwise</returns>
    public static bool ChanceSeeded(float chance, long seed) {
        var rng = new SplitMix64(unchecked((ulong)seed));
        return NextChance(ref rng, chance);
    }

    /// <summary>
    /// Returns an array of <paramref name="count"/> random bytes using <paramref name="seed"/> as a seed
    /// </summary>
    /// <param name="count">The number of bytes to generate</param>
    /// <param name="seed">Custom seed</param>
    /// <returns>An array of <paramref name="count"/> random bytes</returns>
    public static byte[] BytesSeeded(int count, long seed) {
        var rng = new SplitMix64(unchecked((ulong)seed));
        return NextBytes(ref rng, count);
    }

    /// <summary>
    /// Advances the shared generator and returns the next raw 64-bit word.
    /// </summary>
    private static ulong NextWord() => s_RandomProvider.NextUInt64();

    /// <summary>
    /// Maps a raw 64-bit word to a float in <c>[0, 1)</c> using its top 24 bits (float's mantissa width).
    /// </summary>
    private static float ToFloat32(ulong word) => (word >> 40) * (1.0f / (1u << 24));

    /// <summary>
    /// Maps a raw 64-bit word to a double in <c>[0, 1)</c> using its top 53 bits (double's mantissa width).
    /// </summary>
    private static double ToFloat64(ulong word) => (word >> 11) * (1.0 / (1ul << 53));

    // --- Generic draw cores. Shared by the global stream (via the boxed provider) and the seeded helpers
    // --- (via a local struct generator), so distribution logic lives once. `ref TRng` monomorphizes for the
    // --- local-struct case (zero dispatch) and aliases the boxed provider for the global case.

    private static float NextFloat<TRng>(ref TRng rng) where TRng : IRandomProvider => ToFloat32(rng.NextUInt64());

    private static double NextDouble<TRng>(ref TRng rng) where TRng : IRandomProvider => ToFloat64(rng.NextUInt64());

    private static bool NextChance<TRng>(ref TRng rng, float chance) where TRng : IRandomProvider {
        if (chance <= 0.0f)
            return false;
        if (chance >= 1.0f)
            return true;
        return NextDouble(ref rng) < chance;
    }

    private static byte[] NextBytes<TRng>(ref TRng rng, int count) where TRng : IRandomProvider {
        var buffer = new byte[count];
        for (var i = 0; i < buffer.Length; i++) {
            buffer[i] = (byte)(uint)(rng.NextUInt64() >> 32);
        }

        return buffer;
    }

    private static int NextRange<TRng>(ref TRng rng, int min, int max) where TRng : IRandomProvider {
        if (max <= min)
            return min;
        var range = (uint)((long)max - min);
        return (int)(min + NextBoundedUInt32(ref rng, range));
    }

    private static int NextRangeInclusive<TRng>(ref TRng rng, int min, int max) where TRng : IRandomProvider {
        if (max <= min)
            return min;
        var count = (long)max - min + 1L;
        if (count > uint.MaxValue)
            return (int)(min + (uint)(rng.NextUInt64() >> 32)); // full [int.MinValue, int.MaxValue] span: every uint offset is valid
        return (int)(min + NextBoundedUInt32(ref rng, (uint)count));
    }

    private static float NextRangeFloat<TRng>(ref TRng rng, float min, float max) where TRng : IRandomProvider {
        if (max <= (double)min)
            return min;

        // In double, so that max - min cannot overflow. Converting back to float can still round up to max, which
        // the range excludes: the largest float below max is returned then.
        var value = (float)(NextFloat(ref rng) * ((double)max - min) + min);
        return value < max ? value : FloatBelow(max);
    }

    /// <summary>The largest float that is less than <paramref name="value"/>, which is finite.</summary>
    private static float FloatBelow(float value) {
        if (value == 0.0f)
            return -float.Epsilon;
        var bits = BitConverter.SingleToInt32Bits(value);
        return BitConverter.Int32BitsToSingle(value > 0.0f ? bits - 1 : bits + 1);
    }

    /// <summary>
    /// Returns a uniformly distributed <see cref="uint"/> in <c>[0, <paramref name="range"/>)</c> using Lemire's
    /// method: a single multiply in the common path, with rejection only for the rare biased tail.
    /// </summary>
    private static uint NextBoundedUInt32<TRng>(ref TRng rng, uint range) where TRng : IRandomProvider {
        var product = (ulong)range * (uint)(rng.NextUInt64() >> 32);
        var low = (uint)product;

        if (low < range) {
            var threshold = unchecked(0u - range) % range;
            while (low < threshold) {
                product = (ulong)range * (uint)(rng.NextUInt64() >> 32);
                low = (uint)product;
            }
        }

        return (uint)(product >> 32);
    }

    /// <summary>
    /// Puts <see cref="Rand"/> back in the state a new process starts with: the default generator with a seed that
    /// differs on every call, and no pushed states. Replaces a generator assigned through <see cref="RandomProvider"/>.
    /// </summary>
    /// <remarks>
    /// This assembly cannot reference the engine, so it cannot hook play mode itself.
    /// <c>Vecerdi.Extensions.UnityCore</c> calls this when play mode starts and ends in the editor.
    /// </remarks>
    internal static void ResetState() {
        s_StateStack.Clear();
        s_RandomProvider = new Xoshiro256PlusPlus(GenerateNondeterministicSeed());
    }

    private static ulong GenerateNondeterministicSeed()
        => unchecked(((ulong)(uint)Guid.NewGuid().GetHashCode() << 32) | (uint)Guid.NewGuid().GetHashCode());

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
