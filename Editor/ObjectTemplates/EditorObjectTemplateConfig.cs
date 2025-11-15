using Sirenix.OdinInspector;
using UnityEngine;

namespace Vecerdi.Extensions.UnityCore.Editor.ObjectTemplates;

[Serializable, HideReferenceObjectPicker]
internal sealed class EditorObjectTemplateConfig {
    [SerializeField, Required] private GameObject m_TemplatePrefab = null!;
    [SerializeField] private bool m_UnpackPrefab = true;

    public void Deconstruct(out GameObject templatePrefab, out bool unpackPrefab) {
        templatePrefab = m_TemplatePrefab;
        unpackPrefab = m_UnpackPrefab;
    }
}
