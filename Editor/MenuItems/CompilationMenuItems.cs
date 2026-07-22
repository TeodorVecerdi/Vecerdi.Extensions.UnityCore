using System.IO;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditorInternal;
using UnityEngine;

namespace Vecerdi.Extensions.UnityCore.Editor.MenuItems;

internal static class CompilationMenuItems {
    [MenuItem("Vecerdi.Extensions/Recompile Code")]
    private static void TriggerRecompilation() {
        CompilationPipeline.RequestScriptCompilation();
    }

    [MenuItem("Assets/Scripting/Configure Assembly Definition(s)", isValidateFunction: true)]
    private static bool CheckAssemblyDefinitionSelected() {
        return Selection.objects.Any(obj => obj is AssemblyDefinitionAsset);
    }

    [MenuItem("Assets/Scripting/Configure Assembly Definition(s)", priority = -2001)]
    private static void ConfigureAssemblyDefinition() {
        foreach (var assemblyDefinitionAsset in Selection.objects.OfType<AssemblyDefinitionAsset>()) {
            ProcessAssemblyDefinition(assemblyDefinitionAsset);
        }

        AssetDatabase.Refresh();
    }

    private static void ProcessAssemblyDefinition(AssemblyDefinitionAsset assemblyDefinition) {
        var jsonElement = JsonDocument.Parse(assemblyDefinition.text).RootElement;
        var name = jsonElement.GetProperty("name").GetString();
        if (string.IsNullOrEmpty(name)) {
            Debug.LogError("Assembly Definition is missing the 'name' property");
            return;
        }

        var isFirstPartyAssembly = IsFirstPartyAssembly(name);
        var projectRootPath = Path.Combine(Application.dataPath, "..");
        var sourceRspPath = Path.Combine(projectRootPath, "Build", isFirstPartyAssembly ? "FirstParty" : "ThirdParty", "csc.rsp");
        if (!File.Exists(sourceRspPath)) {
            Debug.LogError($"Missing csc.rsp file at {sourceRspPath}");
            return;
        }

        var assemblyDefinitionPath = AssetDatabase.GetAssetPath(assemblyDefinition);
        var assemblyDefinitionDirectory = Path.GetDirectoryName(assemblyDefinitionPath);
        if (string.IsNullOrEmpty(assemblyDefinitionDirectory)) {
            Debug.LogError($"Failed to get directory for {assemblyDefinitionPath}");
            return;
        }

        var destinationRspPath = Path.Combine(assemblyDefinitionDirectory, "csc.rsp");
        File.Copy(sourceRspPath, destinationRspPath, overwrite: true);
    }

    /// <summary>
    /// Determines if the given assembly name should be treated as a first-party assembly.
    /// Uses a CompilationConfiguration asset if available, otherwise falls back to default prefixes.
    /// </summary>
    private static bool IsFirstPartyAssembly(string assemblyName) {
        CompilationConfiguration? compilationConfiguration = null;
        var guids = AssetDatabase.FindAssets("t:CompilationConfiguration");
        if (guids.Length > 0) {
            var path = AssetDatabase.GUIDToAssetPath(guids[0]);
            if (guids.Length > 1) {
                Debug.LogWarning($"Found multiple CompilationConfiguring assets, using the first one ({path})");
            }

            compilationConfiguration = AssetDatabase.LoadAssetAtPath<CompilationConfiguration>(path);
        }

        // Use configuration if available
        if (compilationConfiguration != null) {
            return compilationConfiguration.IsFirstPartyAssembly(assemblyName);
        }

        // Fallback to default behavior
        return assemblyName.StartsWith("Vecerdi.");
    }
}
