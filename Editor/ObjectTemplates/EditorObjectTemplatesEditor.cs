using UnityEditor;

namespace Vecerdi.Extensions.UnityCore.Editor.ObjectTemplates;

/// <summary>
/// Hands <see cref="EditorObjectTemplates"/> to Unity's default inspector, which draws the natively
/// serialized <c>Dictionary&lt;,&gt;</c> (Unity 6.6+). Odin 4.0.2.4 draws a blank inspector for it:
/// its inspector assembly ships the Unity-dictionary property resolver, but the shipped
/// <c>Sirenix.Serialization.dll</c> still answers "Unity will not serialize this" for every
/// <c>Dictionary&lt;,&gt;</c> (<c>UnitySerializationUtility.GuessIfUnityWillSerialize</c> has no
/// dictionary branch), so the field never becomes a property. Delete this once a Sirenix release
/// fixes the serializer side.
/// </summary>
[CustomEditor(typeof(EditorObjectTemplates))]
internal sealed class EditorObjectTemplatesEditor : UnityEditor.Editor {
}
