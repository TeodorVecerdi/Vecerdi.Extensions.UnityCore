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
}
