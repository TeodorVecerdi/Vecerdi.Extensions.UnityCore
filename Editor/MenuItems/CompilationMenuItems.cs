using System.Reflection;
using UnityEditor;
using UnityEditor.Compilation;

namespace Vecerdi.Extensions.UnityCore.Editor.MenuItems;

internal static class CompilationMenuItems {
    [MenuItem("Vecerdi.Extensions/Recompile Code")]
    private static void TriggerRecompilation() {
        // In MSBuild compilation mode (-enable-msbuild) on Unity 6000.7 the public request still runs Bee, which
        // compiles nothing there and empties Library/ScriptAssemblies. That mode has an internal entry point.
        const BindingFlags staticMembers = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        var usesMSBuild = typeof(CompilationPipeline).GetMethod("IsUsingMSBuild", staticMembers, null, Type.EmptyTypes, null)?.Invoke(null, null) is true;
        var requestMSBuildCompilation = typeof(CompilationPipeline).Assembly
            .GetType("UnityEditor.Scripting.ScriptCompilation.MsBuild.MsBuildCompilationInterface")
            ?.GetMethod("RequestMsBuildScriptCompilation", staticMembers, null, [typeof(bool), typeof(string)], null);
        if (usesMSBuild && requestMSBuildCompilation is not null) {
            requestMSBuildCompilation.Invoke(null, [false, "Vecerdi.Extensions > Recompile Code"]);
            return;
        }

        CompilationPipeline.RequestScriptCompilation();
    }
}
