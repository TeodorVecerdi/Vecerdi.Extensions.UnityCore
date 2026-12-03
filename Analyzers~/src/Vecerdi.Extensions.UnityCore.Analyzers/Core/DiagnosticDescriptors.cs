using Microsoft.CodeAnalysis;

namespace Vecerdi.Extensions.UnityCore.Analyzers;

public static class DiagnosticDescriptors {
    public static readonly DiagnosticDescriptor NonPartialClass = new(
        DiagnosticIds.NonPartialClass,
        "Class must be partial",
        "Class '{0}' must be declared as partial to use [Subscribable]",
        DiagnosticCategory.Usage,
        DiagnosticSeverity.Error,
        true
    );

    public static readonly DiagnosticDescriptor IncompatibleFieldName = new(
        DiagnosticIds.IncompatibleFieldName,
        "Field name is the same as the property name",
        "Field '{0}' would generate a property with the same name. Give the field a prefix such as 'm_' or '_', or a lower-case first letter, or set PropertyName.",
        DiagnosticCategory.Usage,
        DiagnosticSeverity.Warning,
        true
    );

    public static readonly DiagnosticDescriptor PropertyNameCollision = new(
        DiagnosticIds.PropertyNameCollision,
        "Property name collision",
        "Field '{0}' would generate property '{1}' which collides with another field in this class",
        DiagnosticCategory.Usage,
        DiagnosticSeverity.Warning,
        true
    );

    public static readonly DiagnosticDescriptor UnsupportedFieldType = new(
        DiagnosticIds.UnsupportedFieldType,
        "Unsupported field type for [Subscribable]",
        "Field '{0}' has unsupported type '{1}'. Only PriorityEvent or types implementing IReadOnlyNotifiable<T> are supported.",
        DiagnosticCategory.Usage,
        DiagnosticSeverity.Warning,
        true
    );
}
