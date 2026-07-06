using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Vecerdi.Extensions.UnityCore.Editor;

/// <summary>
/// Compatibility helpers for UI Toolkit property drawers hosted by inspectors that embed them
/// through an IMGUI bridge (notably Odin Inspector). Two host-level failure modes are handled:
/// <list type="bullet">
/// <item><b>Decorator doubling</b> — Odin's IMGUI pipeline draws Unity's decorator drawers
/// (Header/Space) itself, while the embedding <see cref="PropertyField"/> also builds its own
/// decorator container from the same attributes. The embedded copy is hidden.</item>
/// <item><b>Orphaned labels</b> — BaseField's aligned-field support keys off the
/// `unity-inspector-element` USS class, which Odin's embedded InspectorElement doesn't carry, so it
/// never activates. Odin aligns field labels itself instead, but skips fields whose PropertyField
/// starts with a Header decorator Label. Labels that nobody aligns are adopted here.</item>
/// </list>
/// Label alignment follows an ownership protocol so it can never fight another aligner: adopt only
/// a label that has no inline width once layout has settled, remember exactly what was written, and
/// permanently stand down the moment the observed value differs from our last write (a foreign
/// writer is alive). Under a healthy host everything here is a no-op.
/// </summary>
public static class UIToolkitDrawerCompat {
    private const string DecoratorContainerClass = "unity-decorator-drawers-container";
    private const string InspectorMainContainerClass = "unity-inspector-main-container";
    private const string BaseFieldLabelClass = "unity-base-field__label";

    /// <summary>Marks labels aligned by us, so they are never used as an alignment source.</summary>
    private const string SelfAlignedLabelClass = "vecerdi-drawer-compat--self-aligned-label";

    // Mirrors the private constants backing BaseField<T>'s aligned-field support.
    private const float LabelWidthRatio = 0.45f;
    private const float LabelExtraPadding = 37.0f;
    private const float LabelBaseMinWidth = 123.0f;
    private const float LabelExtraContextWidth = 1.0f;

    public static void ApplyTo<TValueType>(BaseField<TValueType> field) {
        field.RegisterCallback<AttachToPanelEvent>(_ => field.schedule.Execute(() => HideDuplicateOdinDecorators(field)));
        EnsureLabelAlignment(field);
    }

    private static void HideDuplicateOdinDecorators(VisualElement field) {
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

        var decoratorContainer = propertyField.Q(className: DecoratorContainerClass);
        decoratorContainer?.style.display = DisplayStyle.None;
    }

    private static void EnsureLabelAlignment<TValueType>(BaseField<TValueType> field) {
        var label = field.labelElement;
        var ownsAlignment = false;
        StyleLength lastApplied = default;
        IVisualElementScheduledItem? reconciler = null;

        void StandDown() {
            ownsAlignment = false;
            label.RemoveFromClassList(SelfAlignedLabelClass);
            reconciler?.Pause();
        }

        void Reconcile() {
            var inlineWidth = label.style.width;
            if (ownsAlignment) {
                // A foreign writer (Odin) touched the label since our last write: it owns it now.
                if (inlineWidth != lastApplied) {
                    StandDown();
                    return;
                }
            } else if (inlineWidth.keyword is not StyleKeyword.Null) {
                // BaseField or the host aligns this label; we're not needed.
                StandDown();
                return;
            }

            ownsAlignment = true;
            label.AddToClassList(SelfAlignedLabelClass);
            AlignLabel(field);
            lastApplied = label.style.width;
        }

        // Ownership is only ever *acquired* from the scheduled tick (giving BaseField/Odin the first
        // shot); the geometry callback merely keeps an owned label in sync during layout changes.
        field.RegisterCallback<GeometryChangedEvent>(_ => {
            if (ownsAlignment) Reconcile();
        });
        reconciler = field.schedule.Execute(Reconcile).Every(150);
    }

    private static void AlignLabel<TValueType>(BaseField<TValueType> field) {
        var inspectorElement = field.GetFirstAncestorOfType<InspectorElement>();
        if (inspectorElement is null) return;

        var label = field.labelElement;

        // Preferred: mirror a sibling base-field label that someone else is actively aligning,
        // compensating for any difference in indentation via the world-space x offset.
        foreach (var sibling in inspectorElement.Query<Label>(className: BaseFieldLabelClass).Build()) {
            if (sibling == label) continue;
            if (sibling.ClassListContains(SelfAlignedLabelClass)) continue;
            if (sibling.style.width.keyword is not StyleKeyword.Undefined) continue;

            label.style.width = Mathf.Max(sibling.resolvedStyle.width - (label.worldBound.x - sibling.worldBound.x), 0.0f);
            label.style.minWidth = sibling.style.minWidth;
            label.style.marginLeft = sibling.style.marginLeft;
            return;
        }

        // Fallback: replica of the private BaseField<T>.AlignLabel().
        VisualElement? contextWidthElement = null;
        for (var element = field.hierarchy.parent; element is not null; element = element.hierarchy.parent) {
            if (element.ClassListContains(InspectorMainContainerClass)) {
                contextWidthElement = element;
                break;
            }
        }

        contextWidthElement ??= inspectorElement;
        var contextWidth = contextWidthElement.resolvedStyle.width;
        if (float.IsNaN(contextWidth) || contextWidth <= 0.0f) return;

        var spacing = field.worldBound.x - inspectorElement.worldBound.x - inspectorElement.resolvedStyle.paddingLeft;
        var totalPadding = LabelExtraPadding + spacing + field.resolvedStyle.paddingLeft + field.resolvedStyle.marginLeft;

        label.style.minWidth = Mathf.Max(LabelBaseMinWidth - spacing - field.resolvedStyle.paddingLeft - field.resolvedStyle.marginLeft, 0.0f);
        label.style.width = Mathf.Max(Mathf.Ceil((contextWidth + LabelExtraContextWidth) * LabelWidthRatio) - totalPadding, 0.0f);
    }
}
