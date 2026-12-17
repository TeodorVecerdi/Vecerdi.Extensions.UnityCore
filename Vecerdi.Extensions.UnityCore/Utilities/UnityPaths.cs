using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEngine;

namespace Vecerdi.Extensions.UnityCore.Utilities;

/// <summary>
/// Unity application paths materialized on the main thread very early at startup
/// (SubsystemRegistration at runtime, domain reload in the editor) and exposed as plain
/// statics, so background threads can read them freely. The underlying Application getters
/// are main-thread-only; calling one from a worker thread throws — and when that happens
/// inside a type initializer, the resulting TypeInitializationException permanently poisons
/// the type for the session.
/// </summary>
[NoAutoStaticsCleanup]
public static class UnityPaths {
    private static string? s_PersistentDataPath;
    private static string? s_StreamingAssetsPath;
    private static string? s_TemporaryCachePath;
    private static string? s_DataPath;
    private static string? s_ConsoleLogPath;

    /// <inheritdoc cref="Application.persistentDataPath"/>
    public static string PersistentDataPath => s_PersistentDataPath ?? LazyCapture(ref s_PersistentDataPath, static () => Application.persistentDataPath);

    /// <inheritdoc cref="Application.streamingAssetsPath"/>
    public static string StreamingAssetsPath => s_StreamingAssetsPath ?? LazyCapture(ref s_StreamingAssetsPath, static () => Application.streamingAssetsPath);

    /// <inheritdoc cref="Application.temporaryCachePath"/>
    public static string TemporaryCachePath => s_TemporaryCachePath ?? LazyCapture(ref s_TemporaryCachePath, static () => Application.temporaryCachePath);

    /// <inheritdoc cref="Application.dataPath"/>
    public static string DataPath => s_DataPath ?? LazyCapture(ref s_DataPath, static () => Application.dataPath);

    /// <inheritdoc cref="Application.consoleLogPath"/>
    public static string ConsoleLogPath => s_ConsoleLogPath ?? LazyCapture(ref s_ConsoleLogPath, static () => Application.consoleLogPath);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Initialize() {
        s_PersistentDataPath = Application.persistentDataPath;
        s_StreamingAssetsPath = Application.streamingAssetsPath;
        s_TemporaryCachePath = Application.temporaryCachePath;
        s_DataPath = Application.dataPath;
        s_ConsoleLogPath = Application.consoleLogPath;
    }

#if UNITY_EDITOR
    // Editor domain reload: covers edit-mode tests and editor tooling that never enter play mode.
    [InitializeOnLoadMethod]
    private static void InitializeInEditor() => Initialize();
#endif

    /// <summary>Fallback for exotic first-touch orders (e.g. batch mode before the load hooks
    /// ran): succeeds on the main thread, fails with an actionable message elsewhere instead of
    /// Unity's bare thread-affinity error.</summary>
    private static string LazyCapture(ref string? field, Func<string> getter) {
        try {
            field = getter();
            return field;
        } catch (UnityException ex) {
            throw new InvalidOperationException($"{nameof(UnityPaths)} was first touched from a background thread before startup capture ran; access it once from the main thread first.", ex);
        }
    }
}
