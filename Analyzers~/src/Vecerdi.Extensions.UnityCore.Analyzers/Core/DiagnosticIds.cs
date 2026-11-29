namespace Vecerdi.Extensions.UnityCore.Analyzers;

public static class DiagnosticIds {
    public const string NonPartialClass = "VUC0001";
    public const string IncompatibleFieldName = "VUC0002";
    public const string PropertyNameCollision = "VUC0003";
    // VUC0004 was removed
    public const string UnsupportedFieldType = "VUC0005";

    // Suppressions
    public const string UnityObjectNullCheckThrowHelper = "VUC0006";
    public const string SerializedFieldAutoProperty = "VUC0007";
    public const string OrNullPatternMatching = "VUC0008";
    public const string OrNullCoalescing = "VUC0009";
    public const string OrNullPropagation = "VUC0010";
    public const string OrNullCoalescingAssignment = "VUC0011";
    public const string ShowInInspectorStatic = "VUC0012";
    public const string ShowInInspectorReadonly = "VUC0013";
    public const string ShowInInspectorUnused = "VUC0014";
}
