using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Vecerdi.Extensions.UnityCore.Attributes;

namespace Vecerdi.Extensions.UnityCore.Editor.Attributes;

/// <summary>
/// Pure UI Toolkit drawer for <see cref="AngleAttribute"/>: renders a draggable rotary knob next
/// to a standard bound <see cref="FloatField"/>. Knob interaction always writes values wrapped to
/// [0, 360); typed values are stored as-is.
/// </summary>
[CustomPropertyDrawer(typeof(AngleAttribute))]
[NoAutoStaticsCleanup]
public sealed class AngleAttributeDrawer : PropertyDrawer {
    private const string FieldClass = "angle-field";
    private const string KnobClass = "angle-field__knob";
    private const string KnobActiveClass = "angle-field__knob--active";
    private const string DialClass = "angle-field__dial";
    private const string RingClass = "angle-field__ring";
    private const string IndicatorClass = "angle-field__indicator";

    private static readonly EditorResource<StyleSheet> s_StyleSheet = new("AngleAttribute/AngleDrawer");
    private static bool s_WarnedAboutMissingStyleSheet;

    public override VisualElement CreatePropertyGUI(SerializedProperty property) {
        var field = new FloatField(property.displayName) { tooltip = property.tooltip, bindingPath = property.propertyPath };
        field.AddToClassList(FloatField.alignedFieldUssClassName);
        field.AddToClassList(FieldClass);

        if (s_StyleSheet.Value is { } styleSheet) {
            field.styleSheets.Add(styleSheet);
        } else if (!s_WarnedAboutMissingStyleSheet) {
            s_WarnedAboutMissingStyleSheet = true;
            Debug.LogWarning($"[{nameof(AngleAttributeDrawer)}] Could not load the AngleAttribute/AngleDrawer stylesheet; the angle knob will render unstyled.");
        }

        var ring = new VisualElement { pickingMode = PickingMode.Ignore };
        ring.AddToClassList(RingClass);

        var indicator = new VisualElement { pickingMode = PickingMode.Ignore };
        indicator.AddToClassList(IndicatorClass);

        // The dial is the rotating visual (backing disc + ring + nub); the knob stays unrotated
        // so pointer-local coordinates remain stable.
        var dial = new VisualElement { pickingMode = PickingMode.Ignore };
        dial.AddToClassList(DialClass);
        dial.Add(ring);
        dial.Add(indicator);

        var knob = new VisualElement();
        knob.AddToClassList(KnobClass);
        knob.Add(dial);
        field.Insert(1, knob); // Between the label and the text input

        UIToolkitDrawerCompat.ApplyTo(field);

        field.RegisterValueChangedCallback(evt => dial.style.rotate = new Rotate(evt.newValue));
        field.RegisterCallback<AttachToPanelEvent>(_ => field.schedule.Execute(() => dial.style.rotate = new Rotate(field.value)));

        // Highlight while the numeric field has focus, matching hover/drag highlighting.
        field.RegisterCallback<FocusInEvent>(_ => knob.AddToClassList(KnobActiveClass));
        field.RegisterCallback<FocusOutEvent>(_ => knob.RemoveFromClassList(KnobActiveClass));

        knob.RegisterCallback<PointerDownEvent>(evt => {
            if (evt.button != 0) return;
            knob.CapturePointer(evt.pointerId);
            knob.AddToClassList(KnobActiveClass);
            field.value = AngleFromPointer(knob, evt.localPosition);
            evt.StopPropagation();
        });

        knob.RegisterCallback<PointerMoveEvent>(evt => {
            if (!knob.HasPointerCapture(evt.pointerId)) return;
            field.value = AngleFromPointer(knob, evt.localPosition);
        });

        knob.RegisterCallback<PointerUpEvent>(evt => {
            if (!knob.HasPointerCapture(evt.pointerId)) return;
            knob.ReleasePointer(evt.pointerId);
            knob.RemoveFromClassList(KnobActiveClass);
        });

        return field;
    }

    /// <summary>0° points up, increasing clockwise, wrapped to [0, 360).</summary>
    private static float AngleFromPointer(VisualElement knob, Vector3 localPosition) {
        var delta = (Vector2)localPosition - knob.contentRect.center;
        var angle = Mathf.Atan2(delta.x, -delta.y) * Mathf.Rad2Deg;
        return angle < 0.0f ? angle + 360.0f : angle;
    }
}
