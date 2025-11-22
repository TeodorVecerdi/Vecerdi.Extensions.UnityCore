using Microsoft.CodeAnalysis;

namespace Vecerdi.Extensions.UnityCore.SourceGenerator;

public static class DiagnosticDescriptors {
    public static readonly DiagnosticDescriptor NonPartialClass = new(
        "VUC0001",
        "Class must be partial",
        "Class '{0}' must be declared as partial to use [SubscribableProperty]",
        DiagnosticCategory.Usage,
        DiagnosticSeverity.Error,
        true
    );

    public static readonly DiagnosticDescriptor IncompatibleFieldName = new(
        "VUC0002",
        "Field name is incompatible with property name",
        "Field '{0}' has a name that is incompatible with property naming conventions (missing prefix like 'm_', '_', etc.)",
        DiagnosticCategory.Usage,
        DiagnosticSeverity.Warning,
        true
    );

    public static readonly DiagnosticDescriptor PropertyNameCollision = new(
        "VUC0003",
        "Property name collision",
        "Field '{0}' would generate property '{1}' which collides with another field in this class",
        DiagnosticCategory.Usage,
        DiagnosticSeverity.Warning,
        true
    );
}
