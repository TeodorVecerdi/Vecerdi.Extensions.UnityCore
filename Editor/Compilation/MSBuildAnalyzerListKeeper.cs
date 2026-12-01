#if !UNITY_7000_0_OR_NEWER
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Compilation;

namespace Vecerdi.Extensions.UnityCore.Editor.Compilation;

/// <summary>
/// Keeps the project's Roslyn analyzers in every MSBuild compilation on Unity 6.
/// </summary>
/// <remarks>
/// In MSBuild compilation mode (<c>-enable-msbuild</c>) the editor holds the analyzers that apply to every assembly
/// (PolySharp, Dapper.AOT and the other labelled DLLs outside an assembly definition's folder) in an instance field,
/// <c>MsBuildCompilation._globalAnalyzers</c>, which it fills only when the list of scripts changes. A domain reload
/// empties the field, and the next compilation then writes <c>UnityRoslynAnalyzers.props</c> with Unity's built-in
/// analyzers alone: after the first reload of a session, editing an existing script compiles it without the project's
/// analyzers and source generators. Unity 7 keeps the field across code reloads, so it needs none of this.
/// <para>
/// This puts the list back after each reload. It comes from the previous domain when there was one, and otherwise
/// from the props file, which the startup compilation has just written in full.
/// </para>
/// </remarks>
internal static class MSBuildAnalyzerListKeeper {
    private const string SessionKey = "Vecerdi.Extensions.UnityCore.MSBuildGlobalAnalyzers";
    private const string AnalyzersPropsPath = "Library/MSBuild/UnityProps/Common/UnityRoslynAnalyzers.props";
    private const string SolutionDirMacro = "$(SolutionDir)";
    private const BindingFlags AnyMember = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    [InitializeOnLoadMethod]
    private static void RestoreAfterReload() {
        if (!TryGetAnalyzersField(out var compilation, out var field)) return;

        AssemblyReloadEvents.beforeAssemblyReload += Save;

        if (field.GetValue(compilation) is string[] { Length: > 0 }) return;

        var saved = SessionState.GetString(SessionKey, string.Empty);
        var analyzers = saved.Length > 0 ? saved.Split('\n') : ReadAnalyzersProps();
        if (analyzers.Length == 0) return;

        field.SetValue(compilation, analyzers);
        SessionState.SetString(SessionKey, string.Join('\n', analyzers));
    }

    // The editor refills the field when scripts or analyzers are added or removed, so the latest value is taken
    // along to the next domain.
    private static void Save() {
        if (TryGetAnalyzersField(out var compilation, out var field) && field.GetValue(compilation) is string[] { Length: > 0 } analyzers) {
            SessionState.SetString(SessionKey, string.Join('\n', analyzers));
        }
    }

    private static bool TryGetAnalyzersField(out object compilation, out FieldInfo field) {
        compilation = null!;
        field = null!;

        var usesMSBuild = typeof(CompilationPipeline).GetMethod("IsUsingMSBuild", AnyMember, null, Type.EmptyTypes, null)?.Invoke(null, null) is true;
        if (!usesMSBuild) return false;

        // Reading Instance creates the compilation object, so it is only read once MSBuild mode is known to be on.
        var instance = typeof(CompilationPipeline).Assembly
            .GetType("UnityEditor.Scripting.ScriptCompilation.MsBuild.MsBuildCompilationInterface")
            ?.GetProperty("Instance", AnyMember)
            ?.GetValue(null);
        var analyzersField = instance?.GetType().GetField("_globalAnalyzers", AnyMember);
        if (instance is null || analyzersField is null || analyzersField.FieldType != typeof(string[])) return false;

        compilation = instance;
        field = analyzersField;
        return true;
    }

    // The editor writes a path inside the project as $(SolutionDir) and the path from the project folder, and any
    // other path in full; the field holds them without the macro.
    private static string[] ReadAnalyzersProps() {
        if (!File.Exists(AnalyzersPropsPath)) return [];

        const string itemStart = "<Analyzer Include=\"";
        var analyzers = new List<string>();
        foreach (var line in File.ReadLines(AnalyzersPropsPath)) {
            var start = line.IndexOf(itemStart, StringComparison.Ordinal);
            if (start < 0) continue;

            start += itemStart.Length;
            var end = line.IndexOf('"', start);
            if (end < 0) continue;

            var path = line[start..end];
            analyzers.Add(path.StartsWith(SolutionDirMacro, StringComparison.Ordinal) ? path[SolutionDirMacro.Length..] : path);
        }

        return analyzers.ToArray();
    }
}
#endif
