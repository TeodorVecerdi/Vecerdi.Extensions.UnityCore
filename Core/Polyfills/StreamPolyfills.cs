// The BCL has this since .NET 7.
#if !NET7_0_OR_GREATER
using System.Diagnostics;

// ReSharper disable once CheckNamespace
namespace System.IO;

public static class StreamPolyfills {
    extension(Stream stream) {
        public void ReadExactly(Span<byte> buffer) {
            _ = stream.ReadAtLeastCore(buffer, buffer.Length, throwOnEndOfStream: true);
        }

        private int ReadAtLeastCore(Span<byte> buffer, int minimumBytes, bool throwOnEndOfStream) {
            Debug.Assert(minimumBytes <= buffer.Length);

            var totalRead = 0;
            while (totalRead < minimumBytes) {
                var read = stream.Read(buffer[totalRead..]);
                if (read == 0) {
                    if (throwOnEndOfStream) {
                        throw new EndOfStreamException("Unable to read beyond the end of the stream.");
                    }

                    return totalRead;
                }

                totalRead += read;
            }

            return totalRead;
        }
    }
}
#endif
