using Sirenix.OdinInspector;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Vecerdi.Extensions.UnityCore.Editor.ObjectTemplates;

[NoAutoStaticsCleanup]
[CreateAssetMenu(fileName = AssetName, menuName = "Vecerdi/Editor Object Templates")]
internal sealed class EditorObjectTemplates : ScriptableObject {
    /// <summary>File name the asset is looked up by, inside any <see cref="DirectoryLabel"/>-labeled folder.</summary>
    public const string AssetName = "EditorObjectTemplates.asset";

    /// <summary>The folder label <see cref="EditorResources"/> searches. Kept here so messages can name it.</summary>
    public const string DirectoryLabel = "EditorResources";

    private static readonly EditorResource<EditorObjectTemplates> s_Instance = new(AssetName);

    /// <summary>
    /// The project's templates asset. Object templates are a host-project concept: the library ships no
    /// asset, and a project without one simply has no working <c>GameObject/Vecerdi</c> menu items. Check
    /// <see cref="InstanceExists"/> before reading this; it throws when the asset is absent.
    /// </summary>
    public static EditorObjectTemplates Instance => s_Instance.Value ?? throw new InvalidOperationException($"'{AssetName}' not found in any '{DirectoryLabel}'-labeled folder of the project.");
    public static bool InstanceExists => s_Instance.Value is not null;

    // Unity 6.6 serializes Dictionary<,> natively; the asset was migrated off Odin's serializer once
    // the native block held a full copy of the Odin one.
    [DictionaryDisplay(layout = DictionaryLayout.OneColumnWithValueVisible)]
    [SerializeField, Required] private Dictionary<EditorObjectTemplate, EditorObjectTemplateConfig> m_Templates = new();

    public EditorObjectTemplateConfig? GetTemplate(EditorObjectTemplate template) {
        return m_Templates.GetValueOrDefault(template);
    }
}
