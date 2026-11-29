using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Vecerdi.Extensions.UnityCore.Analyzers;

/// <summary>
/// Suppresses the Unity analyzers' null-semantics rules when the Unity object is the result of UnityCore's
/// <c>ObjectExtensions.OrNull</c>, which turns a destroyed object into a real null: UNT0029 (<c>is null</c>),
/// UNT0007 (<c>??</c>), UNT0008 (<c>?.</c>) and UNT0023 (<c>??=</c>).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class OrNullSuppressor : DiagnosticSuppressor {
    private static readonly ImmutableDictionary<string, SuppressionDescriptor> s_ByDiagnosticId = new[] {
        SuppressionDescriptors.OrNullPatternMatching,
        SuppressionDescriptors.OrNullCoalescing,
        SuppressionDescriptors.OrNullPropagation,
        SuppressionDescriptors.OrNullCoalescingAssignment,
    }.ToImmutableDictionary(descriptor => descriptor.SuppressedDiagnosticId);

    public override ImmutableArray<SuppressionDescriptor> SupportedSuppressions => s_ByDiagnosticId.Values.ToImmutableArray();

    public override void ReportSuppressions(SuppressionAnalysisContext context) {
        foreach (var diagnostic in context.ReportedDiagnostics) {
            if (!s_ByDiagnosticId.TryGetValue(diagnostic.Id, out var descriptor))
                continue;

            foreach (var location in SuppressionHelpers.SourceLocations(diagnostic)) {
                if (SuppressionHelpers.FindNode(location, context.CancellationToken) is not { } node)
                    continue;

                if (NullSemanticsOperand(node) is not { } operand)
                    continue;

                var semanticModel = context.GetSemanticModel(location.SourceTree!);
                if (IsOrNullCall(semanticModel, operand, context.CancellationToken)) {
                    context.ReportSuppression(Suppression.Create(descriptor, diagnostic));
                    break;
                }
            }
        }
    }

    /// <summary>The operand whose null semantics the enclosing <c>is</c>, <c>??</c>, <c>?.</c> or <c>??=</c> relies on.</summary>
    private static ExpressionSyntax? NullSemanticsOperand(SyntaxNode node) {
        foreach (var candidate in node.AncestorsAndSelf()) {
            switch (candidate) {
                case IsPatternExpressionSyntax isPattern:
                    return isPattern.Expression;
                case BinaryExpressionSyntax binary when binary.IsKind(SyntaxKind.CoalesceExpression):
                    return binary.Left;
                case AssignmentExpressionSyntax assignment when assignment.IsKind(SyntaxKind.CoalesceAssignmentExpression):
                    return assignment.Left;
                case ConditionalAccessExpressionSyntax conditionalAccess:
                    return conditionalAccess.Expression;
                case StatementSyntax or MemberDeclarationSyntax:
                    return null;
            }
        }

        return null;
    }

    private static bool IsOrNullCall(SemanticModel semanticModel, ExpressionSyntax operand, CancellationToken cancellationToken) {
        if (SuppressionHelpers.WithoutParentheses(operand) is not InvocationExpressionSyntax invocation)
            return false;

        if (semanticModel.GetSymbolInfo(invocation, cancellationToken).Symbol is not IMethodSymbol method)
            return false;

        var definition = method.ReducedFrom ?? method;
        return definition.Name == "OrNull" && definition.ContainingType.ToDisplayString() == ObjectExtensionsType;
    }

    private const string ObjectExtensionsType = "Vecerdi.Extensions.UnityCore.Extensions.ObjectExtensions";
}
