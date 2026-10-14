using System.IO;
using System.Runtime.InteropServices;

namespace Vecerdi.Extensions.UnityCore.AssetManagement;

internal static class PathUtilities {
    /// <summary>
    /// Normalizes a file path to a consistent format for use as an asset key ID.<br/>
    /// Converts to absolute path, replaces backslashes with forward slashes, and converts to lowercase
    /// </summary>
    /// <exception cref="ArgumentException">Thrown if path is null or empty</exception>
    public static string NormalizeFilePath(string path) {
        if (string.IsNullOrWhiteSpace(path)) {
            throw new ArgumentException("Path is null or empty.");
        }

        var fullPath = Path.GetFullPath(path);
        var normalized = fullPath.Replace('\\', '/');
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows)) {
            normalized = normalized.ToLowerInvariant();
        }

        return normalized;
    }
}
