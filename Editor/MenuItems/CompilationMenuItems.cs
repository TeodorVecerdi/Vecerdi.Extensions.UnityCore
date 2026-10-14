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
        return Selection.objects.Any(obj => obj is AssemblyDefinitionAsset) && ResolveCompilationConfiguration(true) != null;
    }

    [MenuItem("Assets/Scripting/Configure Assembly Definition(s)", priority = -2001)]
    private static void ConfigureAssemblyDefinition() {
        var configuration = ResolveCompilationConfiguration(false);
        if (configuration == null) {
            return;
        }

        foreach (var assemblyDefinitionAsset in Selection.objects.OfType<AssemblyDefinitionAsset>()) {
            ProcessAssemblyDefinition(assemblyDefinitionAsset, configuration);
        }

        AssetDatabase.Refresh();
    }

    private static void ProcessAssemblyDefinition(AssemblyDefinitionAsset assemblyDefinition, CompilationConfiguration compilationConfiguration) {
        var jsonElement = JsonDocument.Parse(assemblyDefinition.text).RootElement;
        var name = jsonElement.GetProperty("name").GetString();
        if (string.IsNullOrEmpty(name)) {
            Debug.LogError("Assembly Definition is missing the 'name' property");
            return;
        }

        var assemblyDefinitionPath = AssetDatabase.GetAssetPath(assemblyDefinition);
        var assemblyDefinitionDirectory = Path.GetDirectoryName(assemblyDefinitionPath);
        if (string.IsNullOrEmpty(assemblyDefinitionDirectory)) {
            Debug.LogError($"Failed to get directory for {assemblyDefinitionPath}");
            return;
        }

        var (mode, cscPath, cscContent) = compilationConfiguration.IsFirstPartyAssembly(name)
            ? (compilationConfiguration.FirstPartyCscMode, compilationConfiguration.FirstPartyCscPath, compilationConfiguration.FirstPartyCscContent)
            : (compilationConfiguration.ThirdPartyCscMode, compilationConfiguration.ThirdPartyCscPath, compilationConfiguration.ThirdPartyCscContent);

        var destinationRspPath = Path.Combine(assemblyDefinitionDirectory, "csc.rsp");
        if (mode is CompilationConfiguration.CscMode.File) {
            // FilePath serializes paths relative to the project root; don't rely on the
            // process working directory matching it.
            if (!Path.IsPathRooted(cscPath)) {
                cscPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", cscPath));
            }

            if (!File.Exists(cscPath)) {
                Debug.LogError($"Missing csc.rsp file at {cscPath}");
                return;
            }

            File.Copy(cscPath, destinationRspPath, overwrite: true);
        } else {
            File.WriteAllText(destinationRspPath, cscContent);
        }
    }

    private static CompilationConfiguration? ResolveCompilationConfiguration(bool silent) {
        var guids = AssetDatabase.FindAssets("t:CompilationConfiguration");
        if (guids.Length > 0) {
            var path = AssetDatabase.GUIDToAssetPath(guids[0]);
            if (guids.Length > 1 && !silent) {
                Debug.LogWarning($"Found multiple CompilationConfiguring assets, using the first one ({path})");
            }

            return AssetDatabase.LoadAssetAtPath<CompilationConfiguration>(path);
        }

        return null;
    }
}
