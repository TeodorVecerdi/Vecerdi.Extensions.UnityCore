using Sirenix.OdinInspector;
using Sirenix.Serialization;
using UnityEngine;

namespace Vecerdi.Extensions.UnityCore.Editor.ObjectTemplates;

internal sealed class EditorObjectTemplates : SerializedScriptableObject {
    private static readonly EditorResource<EditorObjectTemplates> s_Instance = new("EditorObjectTemplates.asset");

    public static EditorObjectTemplates Instance => s_Instance.Value ?? throw new InvalidOperationException("EditorObjectTemplates not found in the project.");
    public static bool InstanceExists => s_Instance.Value is not null;

    [DictionaryDrawerSettings(DisplayMode = DictionaryDisplayOptions.ExpandedFoldout)]
#pragma warning disable UAC1009 // Serialized by Odin Serializer, not Unity.
    [OdinSerialize, SerializeField, Required] private Dictionary<EditorObjectTemplate, EditorObjectTemplateConfig> m_Templates = new();
#pragma warning restore UAC1009

    public EditorObjectTemplateConfig? GetTemplate(EditorObjectTemplate template) {
        return m_Templates.GetValueOrDefault(template);
    }
}
