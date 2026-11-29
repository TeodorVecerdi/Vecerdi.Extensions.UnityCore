using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Vecerdi.Extensions.UnityCore.Analyzers;

/// <summary>
/// Suppresses IDE0032 (use auto property) when the backing field is <c>[SerializeField]</c> or
/// <c>[SerializeReference]</c>: Unity would serialize the auto-property's backing field under a different name, so
/// existing data would be lost.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class SerializedFieldAutoPropertySuppressor : DiagnosticSuppressor {
    public override ImmutableArray<SuppressionDescriptor> SupportedSuppressions
        => ImmutableArray.Create(SuppressionDescriptors.SerializedFieldAutoProperty);

    public override void ReportSuppressions(SuppressionAnalysisContext context) {
        foreach (var diagnostic in context.ReportedDiagnostics) {
            if (diagnostic.Id != SuppressionDescriptors.SerializedFieldAutoProperty.SuppressedDiagnosticId)
                continue;

            foreach (var location in SuppressionHelpers.SourceLocations(diagnostic)) {
                if (SuppressionHelpers.FindNode(location, context.CancellationToken) is not { } node)
                    continue;

                var semanticModel = context.GetSemanticModel(location.SourceTree!);
                if (InvolvesSerializedField(semanticModel, node, context.CancellationToken)) {
                    context.ReportSuppression(Suppression.Create(SuppressionDescriptors.SerializedFieldAutoProperty, diagnostic));
                    break;
                }
            }
        }
    }

    /// <summary>
    /// Whether the node declares a serialized field, or is a property that reads one (the diagnostic may sit on either).
    /// </summary>
    private static bool InvolvesSerializedField(SemanticModel semanticModel, SyntaxNode node, CancellationToken cancellationToken) {
        switch (SuppressionHelpers.DeclaredMember(semanticModel, node, cancellationToken)) {
            case IFieldSymbol field:
                return IsSerialized(field);
            case IPropertySymbol:
                var property = node.AncestorsAndSelf().OfType<PropertyDeclarationSyntax>().First();
                foreach (var identifier in property.DescendantNodes().OfType<IdentifierNameSyntax>()) {
                    if (semanticModel.GetSymbolInfo(identifier, cancellationToken).Symbol is IFieldSymbol backingField && IsSerialized(backingField))
                        return true;
                }

                return false;
            default:
                return false;
        }
    }

    private static bool IsSerialized(IFieldSymbol field) {
        return SuppressionHelpers.HasAttribute(field, SuppressionHelpers.SerializeFieldAttribute)
            || SuppressionHelpers.HasAttribute(field, SuppressionHelpers.SerializeReferenceAttribute);
    }
}
