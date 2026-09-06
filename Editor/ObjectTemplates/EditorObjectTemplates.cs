using Sirenix.OdinInspector;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Vecerdi.Extensions.UnityCore.Editor.ObjectTemplates;

[NoAutoStaticsCleanup]
internal sealed class EditorObjectTemplates : ScriptableObject {
    private static readonly EditorResource<EditorObjectTemplates> s_Instance = new("EditorObjectTemplates.asset");

    public static EditorObjectTemplates Instance => s_Instance.Value ?? throw new InvalidOperationException("EditorObjectTemplates not found in the project.");
    public static bool InstanceExists => s_Instance.Value is not null;

    // Unity 6.6 serializes Dictionary<,> natively; the asset was migrated off Odin's serializer once
    // the native block held a full copy of the Odin one.
    [DictionaryDisplay(layout = DictionaryLayout.OneColumnWithValueVisible)]
    [SerializeField, Required] private Dictionary<EditorObjectTemplate, EditorObjectTemplateConfig> m_Templates = new();

    public EditorObjectTemplateConfig? GetTemplate(EditorObjectTemplate template) {
        return m_Templates.GetValueOrDefault(template);
    }
}
