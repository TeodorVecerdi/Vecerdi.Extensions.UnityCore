using Humanizer;
using Humanizer.Localisation;

namespace Vecerdi.Extensions.UnityCore.Extensions;

public static class TimeSpanExtensions {
    /// <summary>
    /// Humanize a TimeSpan into a short form like "1h 43m".
    /// </summary>
    /// <param name="timeSpan">The TimeSpan to format.</param>
    /// <param name="precision">How many non-zero units to include (default 2).</param>
    /// <param name="maxUnit">The maximum unit to display (default Day).</param>
    /// <param name="minUnit">The minimum unit to display (default Millisecond).</param>
    /// <returns>"Xd Yh Zm …" style string</returns>
    public static string HumanizeShort(this TimeSpan timeSpan, int precision = 2, TimeUnit maxUnit = TimeUnit.Day, TimeUnit minUnit = TimeUnit.Millisecond) {
        var humanized = timeSpan.Humanize(precision: precision, maxUnit: maxUnit, minUnit: minUnit, collectionSeparator: " ");
        // Replace long-form units with short ones
        return humanized
            .Replace(" days", "d")
            .Replace(" day", "d")
            .Replace(" hours", "h")
            .Replace(" hour", "h")
            .Replace(" minutes", "m")
            .Replace(" minute", "m")
            .Replace(" seconds", "s")
            .Replace(" second", "s")
            .Replace(" milliseconds", "ms")
            .Replace(" millisecond", "ms");
    }
}
