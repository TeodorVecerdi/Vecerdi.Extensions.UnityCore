using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Vecerdi.Extensions.UnityCore.Analyzers;

/// <summary>
/// Suppresses CA1822 (mark members as static), IDE0044 (make field readonly) and CA1823 (unused field) on members
/// marked with Odin's <c>[ShowInInspector]</c>: Odin reads and edits them, and sorts static members after instance ones.
/// The attribute is matched by name, so UnityCore takes no dependency on Odin.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ShowInInspectorSuppressor : DiagnosticSuppressor {
    private static readonly ImmutableDictionary<string, SuppressionDescriptor> s_ByDiagnosticId = new[] {
        SuppressionDescriptors.ShowInInspectorStatic,
        SuppressionDescriptors.ShowInInspectorReadonly,
        SuppressionDescriptors.ShowInInspectorUnused,
    }.ToImmutableDictionary(descriptor => descriptor.SuppressedDiagnosticId);

    public override ImmutableArray<SuppressionDescriptor> SupportedSuppressions => s_ByDiagnosticId.Values.ToImmutableArray();

    public override void ReportSuppressions(SuppressionAnalysisContext context) {
        foreach (var diagnostic in context.ReportedDiagnostics) {
            if (!s_ByDiagnosticId.TryGetValue(diagnostic.Id, out var descriptor))
                continue;

            foreach (var location in SuppressionHelpers.SourceLocations(diagnostic)) {
                if (SuppressionHelpers.FindNode(location, context.CancellationToken) is not { } node)
                    continue;

                var semanticModel = context.GetSemanticModel(location.SourceTree!);
                var member = SuppressionHelpers.DeclaredMember(semanticModel, node, context.CancellationToken);
                if (member is not null && SuppressionHelpers.HasAttribute(member, SuppressionHelpers.ShowInInspectorAttribute)) {
                    context.ReportSuppression(Suppression.Create(descriptor, diagnostic));
                    break;
                }
            }
        }
    }
}
