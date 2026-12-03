using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Vecerdi.Extensions.UnityCore.Editor.Drawers;

/// <summary>
/// Draws an <see cref="OptionalValue{T}"/> on one row: the label, a toggle for whether the value is set, and the
/// value, which is disabled while the toggle is off.
/// <para>
/// A numeric value is drawn by its own field, which carries the row's label, with the toggle placed between the
/// label and the input: dragging the label then changes the value, as it does for a plain numeric field. Any other
/// value sits beside the toggle in a field that exists only for the label.
/// </para>
/// </summary>
[CustomPropertyDrawer(typeof(OptionalValue<>))]
public sealed class OptionalValueDrawer : PropertyDrawer {
    private const string EnabledPropertyName = "m_Enabled";
    private const string ValuePropertyName = "m_Value";

    public override VisualElement CreatePropertyGUI(SerializedProperty property) {
        return Create(property, preferredLabel ?? property.displayName);
    }

    /// <summary>Whether <paramref name="property"/> is a serialized <see cref="OptionalValue{T}"/>.</summary>
    public static bool IsOptionalValue(SerializedProperty property) {
        return property.propertyType is SerializedPropertyType.Generic
            && property.FindPropertyRelative(EnabledPropertyName) is { propertyType: SerializedPropertyType.Boolean }
            && property.FindPropertyRelative(ValuePropertyName) is not null;
    }

    /// <summary>
    /// Builds the row for <paramref name="property"/>. A drawer that draws the value its own way passes
    /// <paramref name="createLabelledValueField"/>: it is given the value's property and the row's label, and returns
    /// a field that shows that label as its first child (a <see cref="BaseField{TValueType}"/> does).
    /// </summary>
    public static VisualElement Create(SerializedProperty property, string label, Func<SerializedProperty, string, VisualElement>? createLabelledValueField = null) {
        var enabledProperty = property.FindPropertyRelative(EnabledPropertyName);
        var valueProperty = property.FindPropertyRelative(ValuePropertyName);

        var toggle = new Toggle { bindingPath = enabledProperty.propertyPath };
        toggle.style.marginLeft = 0.0f;
        toggle.style.marginRight = 4.0f;
        toggle.style.flexShrink = 0.0f;

        var labelledValueField = createLabelledValueField?.Invoke(valueProperty, label) ?? CreateNumericField(valueProperty, label);
        var field = labelledValueField is not null
            ? InsertToggle(labelledValueField, toggle, enabledProperty)
            : new OptionalValueField(label, toggle, new PropertyField(valueProperty, ""), enabledProperty);

        field.tooltip = property.tooltip;
        field.AddToClassList(BaseField<bool>.alignedFieldUssClassName);
        UIToolkitDrawerCompat.ApplyTo(field);
        return field;
    }

    /// <summary>The field Unity would draw for a numeric property, created here so that it exists before binding.</summary>
    private static VisualElement? CreateNumericField(SerializedProperty property, string label) {
        VisualElement? field = (property.propertyType, property.numericType) switch {
            (SerializedPropertyType.Float, SerializedPropertyNumericType.Double) => new DoubleField(label),
            (SerializedPropertyType.Float, _) => new FloatField(label),
            (SerializedPropertyType.Integer, SerializedPropertyNumericType.Int64) => new LongField(label),
            (SerializedPropertyType.Integer, SerializedPropertyNumericType.UInt32) => new UnsignedIntegerField(label),
            (SerializedPropertyType.Integer, SerializedPropertyNumericType.UInt64) => new UnsignedLongField(label),
            (SerializedPropertyType.Integer, _) => new IntegerField(label),
            _ => null,
        };

        if (field is IBindable bindable) {
            bindable.bindingPath = property.propertyPath;
        }

        return field;
    }

    /// <summary>
    /// Puts the toggle after the field's label and ties the rest of the field to it. The label is never greyed out,
    /// it only stops taking the pointer, so that it reads the same as the labels around it.
    /// </summary>
    private static VisualElement InsertToggle(VisualElement labelledField, Toggle toggle, SerializedProperty enabledProperty) {
        var label = labelledField[0];
        labelledField.Insert(1, toggle);

        SetValueEnabled(enabledProperty.boolValue);
        labelledField.TrackPropertyValue(enabledProperty, changed => SetValueEnabled(changed.boolValue));
        return labelledField;

        void SetValueEnabled(bool enabled) {
            label.pickingMode = enabled ? PickingMode.Position : PickingMode.Ignore;
            for (var i = 2; i < labelledField.childCount; i++) {
                labelledField[i].SetEnabled(enabled);
            }
        }
    }

    /// <summary>
    /// A <see cref="BaseField{TValueType}"/> only for its label, which lines up with the inspector's other fields.
    /// Its own value is unused: the toggle and the value field are bound to their properties.
    /// </summary>
    private sealed class OptionalValueField : BaseField<bool> {
        public OptionalValueField(string label, Toggle toggle, VisualElement valueField, SerializedProperty enabledProperty) : base(label, new VisualElement()) {
            style.alignItems = Align.Center; // The label stays centred beside a value taller than one line

            valueField.style.flexGrow = 1.0f;
            valueField.style.flexShrink = 1.0f;
            valueField.SetEnabled(enabledProperty.boolValue);
            this.TrackPropertyValue(enabledProperty, changed => valueField.SetEnabled(changed.boolValue));

            var input = this.Q(className: inputUssClassName);
            input.style.flexDirection = FlexDirection.Row;
            input.style.alignItems = Align.Center;
            input.Add(toggle);
            input.Add(valueField);
        }
    }
}
