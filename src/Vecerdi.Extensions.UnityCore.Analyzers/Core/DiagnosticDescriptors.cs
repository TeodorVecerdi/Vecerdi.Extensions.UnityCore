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
        "Field name is incompatible with property name",
        "Field '{0}' has a name that is incompatible with property naming conventions (missing prefix like 'm_', '_', etc.)",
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

    public static readonly SuppressionDescriptor SuppressAwaitableMotionHandle = new(
        id: DiagnosticIds.SuppressAwaitableMotionHandle,
        suppressedDiagnosticId: "CS4014",
        justification: "MotionHandle instances do not need to be awaited as they're handled by the animation system. If async/await is needed, use .ToUniTask()."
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
