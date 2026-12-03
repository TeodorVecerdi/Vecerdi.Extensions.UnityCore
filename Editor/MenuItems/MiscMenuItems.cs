using System.IO;
using UnityEditor;
using UnityEngine;

namespace Vecerdi.Extensions.UnityCore.Editor.MenuItems;

internal static class MiscMenuItems {
    [MenuItem("Vecerdi.Extensions/Open Persistent Data Path")]
    private static void OpenPersistentDataPath() {
        // Unity creates the folder the first time the application runs; create it so there is something to open.
        var path = Application.persistentDataPath;
        Directory.CreateDirectory(path);

        // Revealing an entry opens the file browser inside the folder. Revealing an empty folder would open its
        // parent with the folder selected, so an empty folder is opened directly.
        var firstEntry = Directory.EnumerateFileSystemEntries(path).FirstOrDefault();
        if (firstEntry is not null) {
            EditorUtility.RevealInFinder(firstEntry);
        } else {
            EditorUtility.OpenWithDefaultApp(path);
        }
    }

    [MenuItem("Vecerdi.Extensions/Assets/Reserialize Selected Assets", validate = true)]
    private static bool CanReserializeSelection() => Selection.assetGUIDs.Length > 0;

    [MenuItem("Vecerdi.Extensions/Assets/Reserialize Selected Assets")]
    private static void ReserializeSelection() {
        var guids = Selection.assetGUIDs;
        var assetPaths = guids.Select(AssetDatabase.GUIDToAssetPath).ToArray();
        AssetDatabase.ForceReserializeAssets(assetPaths);
    }
}
