using System.IO;
using Microsoft.Extensions.Logging;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditorInternal;
using UnityEngine;
using Vecerdi.Extensions.Logging;

namespace Vecerdi.Extensions.UnityCore.Editor.MenuItems;

internal static class CompilationMenuItems {
    private static CompilationConfiguration? s_CachedConfig;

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
        var logger = UnityLoggerFactory.CreateLogger(typeof(CompilationMenuItems).FullName ?? nameof(CompilationMenuItems));
        var jsonElement = JsonDocument.Parse(assemblyDefinition.text).RootElement;
        var name = jsonElement.GetProperty("name").GetString();
        if (string.IsNullOrEmpty(name)) {
            logger.LogError("Assembly Definition is missing the 'name' property");
            return;
        }

        var isFirstPartyAssembly = IsFirstPartyAssembly(name);
        var projectRootPath = Path.Combine(Application.dataPath, "..");
        var sourceRspPath = Path.Combine(projectRootPath, "Build", isFirstPartyAssembly ? "FirstParty" : "ThirdParty", "csc.rsp");
        if (!File.Exists(sourceRspPath)) {
            logger.LogError("Missing csc.rsp file at {SourceRspPath}", sourceRspPath);
            return;
        }

        var assemblyDefinitionPath = AssetDatabase.GetAssetPath(assemblyDefinition);
        var assemblyDefinitionDirectory = Path.GetDirectoryName(assemblyDefinitionPath);
        if (string.IsNullOrEmpty(assemblyDefinitionDirectory)) {
            logger.LogError("Failed to get directory for {AssemblyDefinitionPath}", assemblyDefinitionPath);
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
        // Try to find configuration asset (cached for performance)
        if (s_CachedConfig == null) {
            var guids = AssetDatabase.FindAssets("t:CompilationConfiguration");
            if (guids.Length > 0) {
                var path = AssetDatabase.GUIDToAssetPath(guids[0]);
                s_CachedConfig = AssetDatabase.LoadAssetAtPath<CompilationConfiguration>(path);
            }
        }

        // Use configuration if available
        if (s_CachedConfig != null) {
            return s_CachedConfig.IsFirstPartyAssembly(assemblyName);
        }

        // Fallback to default behavior (Vecerdi only, removed MediaVault hardcoding)
        return assemblyName.StartsWith("Vecerdi.");
    }
}
