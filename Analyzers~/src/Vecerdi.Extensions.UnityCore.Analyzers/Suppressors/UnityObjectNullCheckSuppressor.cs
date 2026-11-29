using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Vecerdi.Extensions.UnityCore.Analyzers;

/// <summary>
/// Suppresses CA1510 (use <c>ArgumentNullException.ThrowIfNull</c>) on <c>if (x == null) throw …</c> when <c>x</c> is a
/// <c>UnityEngine.Object</c>: Unity's <c>==</c> also catches a destroyed object, which <c>ThrowIfNull</c> would let
/// through. A check written as <c>x is null</c> already ignores destroyed objects, so CA1510 stays on it.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UnityObjectNullCheckSuppressor : DiagnosticSuppressor {
    public override ImmutableArray<SuppressionDescriptor> SupportedSuppressions
        => ImmutableArray.Create(SuppressionDescriptors.UnityObjectNullCheckThrowHelper);

    public override void ReportSuppressions(SuppressionAnalysisContext context) {
        foreach (var diagnostic in context.ReportedDiagnostics) {
            if (diagnostic.Id != SuppressionDescriptors.UnityObjectNullCheckThrowHelper.SuppressedDiagnosticId)
                continue;

            foreach (var location in SuppressionHelpers.SourceLocations(diagnostic)) {
                if (SuppressionHelpers.FindNode(location, context.CancellationToken) is not { } node)
                    continue;

                if (node.AncestorsAndSelf().OfType<IfStatementSyntax>().FirstOrDefault() is not { } ifStatement)
                    continue;

                if (EqualityNullCheckOperand(ifStatement.Condition) is not { } operand)
                    continue;

                var type = context.GetSemanticModel(location.SourceTree!).GetTypeInfo(operand, context.CancellationToken).Type;
                if (SuppressionHelpers.IsUnityObject(type)) {
                    context.ReportSuppression(Suppression.Create(SuppressionDescriptors.UnityObjectNullCheckThrowHelper, diagnostic));
                    break;
                }
            }
        }
    }

    /// <summary>The operand of <c>operand == null</c> or <c>null == operand</c>.</summary>
    private static ExpressionSyntax? EqualityNullCheckOperand(ExpressionSyntax condition) {
        if (SuppressionHelpers.WithoutParentheses(condition) is not BinaryExpressionSyntax binary || !binary.IsKind(SyntaxKind.EqualsExpression))
            return null;

        var left = SuppressionHelpers.WithoutParentheses(binary.Left);
        var right = SuppressionHelpers.WithoutParentheses(binary.Right);
        if (right.IsKind(SyntaxKind.NullLiteralExpression))
            return left;

        return left.IsKind(SyntaxKind.NullLiteralExpression) ? right : null;
    }
}
