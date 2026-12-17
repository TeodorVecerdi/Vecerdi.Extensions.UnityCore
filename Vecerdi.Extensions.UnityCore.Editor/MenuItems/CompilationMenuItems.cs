using UnityEditor;
using UnityEditor.Compilation;

namespace Vecerdi.Extensions.UnityCore.Editor.MenuItems;

internal static class CompilationMenuItems {
    [MenuItem("Vecerdi.Extensions/Recompile Code")]
    private static void TriggerRecompilation() {
        CompilationPipeline.RequestScriptCompilation();
    }
}
