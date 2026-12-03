using Unity.Scripting.LifecycleManagement;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Vecerdi.Extensions.UnityCore.Attributes;
using Vecerdi.Extensions.UnityCore.Editor.Drawers;

namespace Vecerdi.Extensions.UnityCore.Editor.Attributes;

/// <summary>
/// Pure UI Toolkit drawer for <see cref="AngleAttribute"/>: renders a draggable rotary knob next
/// to the standard bound numeric field for the property's type (float, double or an integer type).
/// Knob interaction always writes values wrapped to [0, 360), in whole degrees for an integer
/// field; typed values are stored as-is.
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
        var label = preferredLabel ?? property.displayName;

        // The attribute sits on the field, so on an OptionalValue<float> this drawer is asked to draw the whole
        // optional: the knob then draws its value.
        if (OptionalValueDrawer.IsOptionalValue(property)) {
            return OptionalValueDrawer.Create(property, label, static (value, valueLabel) => CreateAngleField(value, valueLabel));
        }

        var field = CreateAngleField(property, label);
        field.AddToClassList(FloatField.alignedFieldUssClassName);
        UIToolkitDrawerCompat.ApplyTo(field);
        return field;
    }

    /// <summary>The numeric field for the property's type, with the knob added. A field that is not numeric gets a float field.</summary>
    private static VisualElement CreateAngleField(SerializedProperty property, string label) {
        return (property.propertyType, property.numericType) switch {
            (SerializedPropertyType.Float, SerializedPropertyNumericType.Double) => AddKnob(new DoubleField(label), property, static value => (float)value, static degrees => degrees),
            (SerializedPropertyType.Integer, SerializedPropertyNumericType.Int64) => AddKnob(new LongField(label), property, static value => value, static degrees => WholeDegrees(degrees)),
            (SerializedPropertyType.Integer, SerializedPropertyNumericType.UInt32) => AddKnob(new UnsignedIntegerField(label), property, static value => value, static degrees => (uint)WholeDegrees(degrees)),
            (SerializedPropertyType.Integer, SerializedPropertyNumericType.UInt64) => AddKnob(new UnsignedLongField(label), property, static value => value, static degrees => (ulong)WholeDegrees(degrees)),
            (SerializedPropertyType.Integer, _) => AddKnob(new IntegerField(label), property, static value => value, static degrees => WholeDegrees(degrees)),
            _ => AddKnob(new FloatField(label), property, static value => value, static degrees => degrees),
        };
    }

    /// <summary>The knob's angle for a field that holds whole degrees: rounded, and 360 becomes 0.</summary>
    private static int WholeDegrees(float degrees) => Mathf.RoundToInt(degrees) % 360;

    private static TextValueField<TValue> AddKnob<TValue>(TextValueField<TValue> field, SerializedProperty property, Func<TValue, float> toDegrees, Func<float, TValue> fromDegrees) {
        field.tooltip = property.tooltip;
        field.bindingPath = property.propertyPath;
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
        field.Insert(field.IndexOf(field.Q(className: BaseField<TValue>.inputUssClassName)), knob); // Before the text input, after the label if there is one

        field.RegisterValueChangedCallback(evt => dial.style.rotate = new Rotate(toDegrees(evt.newValue)));
        field.RegisterCallback<AttachToPanelEvent>(_ => field.schedule.Execute(() => dial.style.rotate = new Rotate(toDegrees(field.value))));

        // Highlight while the numeric field has focus, matching hover/drag highlighting.
        field.RegisterCallback<FocusInEvent>(_ => knob.AddToClassList(KnobActiveClass));
        field.RegisterCallback<FocusOutEvent>(_ => knob.RemoveFromClassList(KnobActiveClass));

        knob.RegisterCallback<PointerDownEvent>(evt => {
            if (evt.button != 0) return;
            knob.CapturePointer(evt.pointerId);
            knob.AddToClassList(KnobActiveClass);
            field.value = fromDegrees(AngleFromPointer(knob, evt.localPosition));
            evt.StopPropagation();
        });

        knob.RegisterCallback<PointerMoveEvent>(evt => {
            if (!knob.HasPointerCapture(evt.pointerId)) return;
            field.value = fromDegrees(AngleFromPointer(knob, evt.localPosition));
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
