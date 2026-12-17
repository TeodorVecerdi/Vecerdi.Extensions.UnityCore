using System.IO;
using JetBrains.Annotations;
using Unity.Scripting.LifecycleManagement;
using UnityEditor;

namespace Vecerdi.Extensions.UnityCore.Editor;

[InitializeOnLoad]
[NoAutoStaticsCleanup]
public static class EditorResources {
    public const string DirectoryLabel = "EditorResources";
    private static readonly string[] s_EditorResourcesDirectoryPaths;
    private static readonly string[] s_EditorResourcesDirectoryPhysicalPaths;

    private static readonly Dictionary<string, string> s_Index = new();

    static EditorResources() {
        s_EditorResourcesDirectoryPaths = AssetDatabase.FindAssets($"l:{DirectoryLabel} t:Folder")
            .Select(AssetDatabase.GUIDToAssetPath)
            .Select(path => path.Replace('\\', '/'))
            .ToArray();

        // FileUtil.GetPhysicalPath resolves package paths to their physical location (embedded,
        // local file: references, and registry packages in the package cache alike) and leaves
        // Assets/ paths project-relative, which System.IO resolves against the project root —
        // the editor's working directory.
        s_EditorResourcesDirectoryPhysicalPaths = s_EditorResourcesDirectoryPaths
            .Select(path => FileUtil.GetPhysicalPath(path).Replace('\\', '/'))
            .ToArray();
    }

    [MustUseReturnValue]
    public static string? GetAssetPath<T>(string path) where T : Object {
        var indexKey = $"{path} : {typeof(T).FullName}";
        if (s_Index.TryGetValue(indexKey, out var indexedAssetPath)) {
            var asset = AssetDatabase.LoadAssetAtPath<T>(indexedAssetPath);
            if (asset != null) {
                return indexedAssetPath;
            }

            s_Index.Remove(indexKey);
        }

        // If the path already contains an extension, try to load directly
        var extension = Path.GetExtension(path);
        if (!string.IsNullOrEmpty(extension)) {
            foreach (var editorResourcesPath in s_EditorResourcesDirectoryPaths) {
                var assetPath = NormalizeAssetPath($"{editorResourcesPath}/{path}");
                if (AssetDatabase.LoadAssetAtPath<T>(assetPath) is not null) {
                    s_Index[indexKey] = assetPath;
                    return assetPath;
                }
            }

            return null;
        }

        // Otherwise, search for the asset
        foreach (var editorResourcesPath in s_EditorResourcesDirectoryPhysicalPaths) {
            var fullAssetPath = Path.Combine(editorResourcesPath, path);
            var directoryPath = Path.GetDirectoryName(fullAssetPath)!;
            var fileName = Path.GetFileNameWithoutExtension(fullAssetPath);
            if (!Directory.Exists(directoryPath)) continue;

            foreach (var file in Directory.EnumerateFiles(directoryPath, $"{fileName}.*")) {
                if (Path.GetExtension(file) == ".meta") continue;

                // Maps package-cache/local-package physical paths back to Packages/<id>/...;
                // project-relative Assets/ paths pass through unchanged.
                var assetPath = NormalizeAssetPath(FileUtil.GetLogicalPath(file.Replace('\\', '/')));
                if (AssetDatabase.LoadAssetAtPath<T>(assetPath) is not null) {
                    s_Index[indexKey] = assetPath;
                    return assetPath;
                }
            }
        }

        return null;
    }

    [MustUseReturnValue]
    public static T? Load<T>(string path) where T : Object {
        var assetPath = GetAssetPath<T>(path);
        return !string.IsNullOrEmpty(assetPath) ? AssetDatabase.LoadAssetAtPath<T>(assetPath) : null;
    }

    [MustUseReturnValue]
    public static T? Find<T>(string query) where T : Object {
        // AssetDatabase.FindAssets searches the whole project when it is given no folders.
        if (s_EditorResourcesDirectoryPaths.Length is 0) return null;

        if (!query.Contains('/', StringComparison.Ordinal)) {
            var assetGuids = AssetDatabase.FindAssets($"{query} t:{typeof(T).Name}", s_EditorResourcesDirectoryPaths);
            if (assetGuids.Length is 0) return null;
            var assetPath = AssetDatabase.GUIDToAssetPath(assetGuids[0]);
            return AssetDatabase.LoadAssetAtPath<T>(assetPath);
        }

        return FindAssetAtPath<T>(query);
    }

    [MustUseReturnValue]
    public static IEnumerable<T> FindAll<T>(string query) where T : Object {
        // AssetDatabase.FindAssets searches the whole project when it is given no folders.
        if (s_EditorResourcesDirectoryPaths.Length is 0) return Array.Empty<T>();

        if (!query.Contains('/', StringComparison.Ordinal)) {
            var assetGuids = AssetDatabase.FindAssets($"{query} t:{typeof(T).Name}", s_EditorResourcesDirectoryPaths);
            if (assetGuids.Length is 0) return Array.Empty<T>();

            return assetGuids.Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<T>)
                .Where(static asset => asset != null);
        }

        return FindAllAssetsAtPath<T>(query);
    }

    private static T? FindAssetAtPath<T>(string query) where T : Object {
        var lastSlashIndex = query.LastIndexOf('/');
        var name = query[(lastSlashIndex + 1)..];
        var path = query[..lastSlashIndex];
        var assetGuids = AssetDatabase.FindAssets($"{name} t:{typeof(T).Name}", s_EditorResourcesDirectoryPaths);

        foreach (var assetGuid in assetGuids) {
            var assetPath = AssetDatabase.GUIDToAssetPath(assetGuid).Replace('\\', '/');
            foreach (var editorResourcesPath in s_EditorResourcesDirectoryPaths) {
                if (!assetPath.StartsWith(editorResourcesPath, StringComparison.OrdinalIgnoreCase)) {
                    continue;
                }

                var relativePath = assetPath[editorResourcesPath.Length..];
                if (relativePath.Contains(path, StringComparison.OrdinalIgnoreCase)) {
                    return AssetDatabase.LoadAssetAtPath<T>(assetPath);
                }
            }

            if (assetPath.Contains(path, StringComparison.OrdinalIgnoreCase)) {
                return AssetDatabase.LoadAssetAtPath<T>(assetPath);
            }
        }

        return null;
    }

    private static string NormalizeAssetPath(string path) {
        path = path.Replace('\\', '/');
        while (path.Contains("//", StringComparison.Ordinal)) {
            path = path.Replace("//", "/", StringComparison.Ordinal);
        }

        return path;
    }

    private static IEnumerable<T> FindAllAssetsAtPath<T>(string query) where T : Object {
        var lastSlashIndex = query.LastIndexOf('/');
        var name = query[(lastSlashIndex + 1)..];
        var path = query[..lastSlashIndex];
        var assetGuids = AssetDatabase.FindAssets($"{name} t:{typeof(T).Name}", s_EditorResourcesDirectoryPaths);

        foreach (var assetGuid in assetGuids) {
            var assetPath = AssetDatabase.GUIDToAssetPath(assetGuid).Replace('\\', '/');
            var found = false;
            foreach (var editorResourcesPath in s_EditorResourcesDirectoryPaths) {
                if (!assetPath.StartsWith(editorResourcesPath, StringComparison.OrdinalIgnoreCase)) {
                    continue;
                }

                var relativePath = assetPath[editorResourcesPath.Length..];
                if (relativePath.Contains(path, StringComparison.OrdinalIgnoreCase)) {
                    found = true;
                    break;
                }
            }

            if (found || assetPath.Contains(path, StringComparison.OrdinalIgnoreCase)) {
                var asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);
                if (asset != null) {
                    yield return asset;
                }
            }
        }
    }
}
