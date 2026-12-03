using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Vecerdi.Extensions.UnityCore.Editor;

/// <summary>
/// Compatibility helper for UI Toolkit property drawers hosted by an inspector that embeds them
/// through an IMGUI bridge (Odin Inspector). It needs no reference to Odin and does nothing without it.
/// <para>
/// Odin's IMGUI pipeline draws Unity's decorator drawers (Header, Space) itself, while the
/// <see cref="PropertyField"/> it embeds also builds its own decorators from the same attributes. That
/// embedded copy causes two problems, and removing it fixes both:
/// </para>
/// <list type="bullet">
/// <item><b>Doubled decorators</b>: the header is drawn twice.</item>
/// <item><b>An orphaned label</b>: BaseField's own label alignment never activates inside Odin's
/// embedded inspector. Odin instead takes over the first Label under the PropertyField, setting its
/// width and its text (from LabelText, for example) on every IMGUI layout pass, but only if that Label
/// is a field label showing the property's display name. A Header's Label comes first, so the field's
/// label is left with its default width and text.</item>
/// </list>
/// </summary>
public static class UIToolkitDrawerCompat {
    private const string DecoratorContainerClass = "unity-decorator-drawers-container";

    public static void ApplyTo<TValueType>(BaseField<TValueType> field) {
        // Scheduled, because the PropertyField adds its decorators after the drawer has built the field.
        field.RegisterCallback<AttachToPanelEvent>(_ => field.schedule.Execute(() => RemoveDuplicateOdinDecorators(field)));
    }

    private static void RemoveDuplicateOdinDecorators(VisualElement field) {
        var propertyField = field.GetFirstAncestorOfType<PropertyField>();
        if (propertyField is null) return;

        var isOdinEmbedded = false;
        for (var ancestor = propertyField.hierarchy.parent; ancestor is not null; ancestor = ancestor.hierarchy.parent) {
            if (ancestor.GetType().FullName is { } typeName && typeName.StartsWith("Sirenix.", StringComparison.Ordinal)) {
                isOdinEmbedded = true;
                break;
            }
        }

        if (!isOdinEmbedded) return;

        // Removed, not hidden: a hidden header Label would still be the first Label Odin finds. Odin looks again
        // whenever the PropertyField's geometry changes, which the removal causes.
        propertyField.Q(className: DecoratorContainerClass)?.RemoveFromHierarchy();
    }
}
