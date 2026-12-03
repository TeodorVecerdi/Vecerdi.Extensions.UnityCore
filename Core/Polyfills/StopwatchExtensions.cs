// The BCL has this since .NET 7.
#if !NET7_0_OR_GREATER
// ReSharper disable once CheckNamespace

namespace System.Diagnostics;

/// <summary>
/// Provides Stopwatch polyfills that mirror the modern .NET API surface.
/// </summary>
public static class StopwatchExtensions {
    // performance-counter frequency, in counts per ticks.
    // This can speed up conversion to ticks.
    private static readonly double s_TickFrequency = (double)TimeSpan.TicksPerSecond / Stopwatch.Frequency;

    extension(Stopwatch) {
        /// <summary>Gets the elapsed time since the <paramref name="startingTimestamp"/> value retrieved using <see cref="Stopwatch.GetTimestamp"/>.</summary>
        /// <param name="startingTimestamp">The timestamp marking the beginning of the time period.</param>
        /// <returns>A <see cref="TimeSpan"/> for the elapsed time between the starting timestamp and the time of this call.</returns>
        public static TimeSpan GetElapsedTime(long startingTimestamp) {
            return Stopwatch.GetElapsedTime(startingTimestamp, Stopwatch.GetTimestamp());
        }

        /// <summary>Gets the elapsed time between two timestamps retrieved using <see cref="Stopwatch.GetTimestamp"/>.</summary>
        /// <param name="startingTimestamp">The timestamp marking the beginning of the time period.</param>
        /// <param name="endingTimestamp">The timestamp marking the end of the time period.</param>
        /// <returns>A <see cref="TimeSpan"/> for the elapsed time between the starting and ending timestamps.</returns>
        public static TimeSpan GetElapsedTime(long startingTimestamp, long endingTimestamp) {
            return new TimeSpan((long)((endingTimestamp - startingTimestamp) * s_TickFrequency));
        }
    }
}
#endif
