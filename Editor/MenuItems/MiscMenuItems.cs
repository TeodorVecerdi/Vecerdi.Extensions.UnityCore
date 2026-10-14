using System.IO;
using UnityEditor;
using UnityEngine;

namespace Vecerdi.Extensions.UnityCore.Editor.MenuItems;

public static class MiscMenuItems {
    [MenuItem("Vecerdi.Extensions/Open Persistent Data Path")]
    private static void OpenPersistentDataPath() {
        var path = Application.persistentDataPath;
        var firstEntry = Directory.EnumerateFileSystemEntries(path).FirstOrDefault();
        EditorUtility.RevealInFinder(firstEntry ?? path);
    }

    [MenuItem("Vecerdi.Extensions/Assets/Reserialize Selected Assets")]
    private static void ReserializeSelection() {
        var guids = Selection.assetGUIDs;
        var assetPaths = guids.Select(AssetDatabase.GUIDToAssetPath).ToArray();
        AssetDatabase.ForceReserializeAssets(assetPaths);
    }
}
