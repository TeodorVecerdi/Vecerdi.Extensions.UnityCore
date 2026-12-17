// The BCL has this since .NET 9.
#if !NET9_0_OR_GREATER
// ReSharper disable once CheckNamespace
namespace System;

/// <summary>
/// Provides Guid version 7 factory polyfills that mirror the modern .NET API surface.
/// </summary>
public static class GuidExtensions {
    extension(Guid) {
        /// <summary>
        /// Creates a new <see cref="Guid"/> according to RFC 9562, following the version 7 format.
        /// </summary>
        public static Guid CreateVersion7() => Guid.CreateVersion7(DateTimeOffset.UtcNow);

        /// <summary>
        /// Creates a new <see cref="Guid"/> according to RFC 9562, following the version 7 format.
        /// </summary>
        /// <param name="timestamp">The timestamp used to determine the Unix Epoch milliseconds.</param>
        /// <exception cref="ArgumentOutOfRangeException">
        /// <paramref name="timestamp"/> represents an offset prior to <see cref="DateTimeOffset.UnixEpoch"/>.
        /// </exception>
        public static Guid CreateVersion7(DateTimeOffset timestamp) {
            var unixTsMs = timestamp.ToUnixTimeMilliseconds();
            ArgumentOutOfRangeException.ThrowIfNegative(unixTsMs, nameof(timestamp));

            Span<byte> randomBytes = stackalloc byte[16];
            Guid.NewGuid().TryWriteBytes(randomBytes);

            // Skip the source Guid's version/variant bytes so the entropy comes from fully random bytes only.
            var versionAndRandom = (short)(((randomBytes[0] << 8) | randomBytes[1]) & 0x0FFF);
            versionAndRandom |= 0x7000;

            return new Guid(
                (int)(unixTsMs >> 16),
                (short)unixTsMs,
                versionAndRandom,
                (byte)(0x80 | (randomBytes[2] & 0x3F)),
                randomBytes[3],
                randomBytes[4],
                randomBytes[5],
                randomBytes[6],
                randomBytes[9],
                randomBytes[10],
                randomBytes[11]
            );
        }
    }
}
#endif
