using System.IO;
using System.Runtime.InteropServices;

namespace Vecerdi.Extensions.UnityCore.AssetManagement;

internal static class PathUtilities {
    /// <summary>
    /// Normalizes a file path to a consistent format for use as an asset key ID.<br/>
    /// Converts to absolute path, replaces backslashes with forward slashes, and converts to lowercase on Windows
    /// and macOS, whose file systems ignore case by default
    /// </summary>
    /// <exception cref="ArgumentException">Thrown if path is null or empty</exception>
    public static string NormalizeFilePath(string path) {
        if (string.IsNullOrWhiteSpace(path)) {
            throw new ArgumentException("Path is null or empty.");
        }

        var fullPath = Path.GetFullPath(path);
        var normalized = fullPath.Replace('\\', '/');
        // There is no API that says whether a path's file system ignores case, so this goes by the platform's
        // default. On a case-sensitive macOS volume, two files whose names differ only in case share an id.
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows) || RuntimeInformation.IsOSPlatform(OSPlatform.OSX)) {
            normalized = normalized.ToLowerInvariant();
        }

        return normalized;
    }
}
