using Microsoft.CodeAnalysis;

namespace Vecerdi.Extensions.UnityCore.Analyzers;

public static class SuppressionDescriptors {
    public static readonly SuppressionDescriptor UnityObjectNullCheckThrowHelper = new(
        DiagnosticIds.UnityObjectNullCheckThrowHelper,
        "CA1510",
        "The argument is a UnityEngine.Object checked with ==, which also catches a destroyed object; ArgumentNullException.ThrowIfNull only sees a real null"
    );

    public static readonly SuppressionDescriptor SerializedFieldAutoProperty = new(
        DiagnosticIds.SerializedFieldAutoProperty,
        "IDE0032",
        "The field is serialized by Unity; an auto-property's backing field would serialize under a different name and lose existing data"
    );

    public static readonly SuppressionDescriptor OrNullPatternMatching = new(
        DiagnosticIds.OrNullPatternMatching,
        "UNT0029",
        "OrNull() turns a destroyed Unity object into a real null, so pattern matching with null is correct on its result"
    );

    public static readonly SuppressionDescriptor OrNullCoalescing = new(
        DiagnosticIds.OrNullCoalescing,
        "UNT0007",
        "OrNull() turns a destroyed Unity object into a real null, so null coalescing is correct on its result"
    );

    public static readonly SuppressionDescriptor OrNullPropagation = new(
        DiagnosticIds.OrNullPropagation,
        "UNT0008",
        "OrNull() turns a destroyed Unity object into a real null, so null propagation is correct on its result"
    );

    public static readonly SuppressionDescriptor OrNullCoalescingAssignment = new(
        DiagnosticIds.OrNullCoalescingAssignment,
        "UNT0023",
        "OrNull() turns a destroyed Unity object into a real null, so coalescing assignment is correct on its result"
    );

    public static readonly SuppressionDescriptor ShowInInspectorStatic = new(
        DiagnosticIds.ShowInInspectorStatic,
        "CA1822",
        "The member is drawn by Odin's [ShowInInspector], which sorts static members after instance ones"
    );

    public static readonly SuppressionDescriptor ShowInInspectorReadonly = new(
        DiagnosticIds.ShowInInspectorReadonly,
        "IDE0044",
        "The field is drawn and edited by Odin's [ShowInInspector]"
    );

    public static readonly SuppressionDescriptor ShowInInspectorUnused = new(
        DiagnosticIds.ShowInInspectorUnused,
        "CA1823",
        "The field is used by Odin's [ShowInInspector]"
    );
}
