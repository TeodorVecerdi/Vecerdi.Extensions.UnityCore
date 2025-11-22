using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Vecerdi.Extensions.UnityCore.SourceGenerator;

/// <summary>
/// Suppresses CS4014 (Because this call is not awaited, execution of the current method continues before the call is completed)
/// warnings for MotionHandle instances from LitMotion library.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class MotionHandleAwaitSuppressor : DiagnosticSuppressor {
    public override ImmutableArray<SuppressionDescriptor> SupportedSuppressions
        => ImmutableArray.Create(DiagnosticDescriptors.SuppressAwaitableMotionHandle);

    public override void ReportSuppressions(SuppressionAnalysisContext context) {
        foreach (var diagnostic in context.ReportedDiagnostics) {
            if (diagnostic.Id != "CS4014")
                continue;

            var location = diagnostic.Location;
            if (!location.IsInSource)
                continue;

            var node = location.SourceTree?.GetRoot(context.CancellationToken).FindNode(location.SourceSpan);
            if (node is not InvocationExpressionSyntax invocation)
                continue;

            var semanticModel = context.GetSemanticModel(location.SourceTree!);
            var typeInfo = semanticModel.GetTypeInfo(invocation);
            if (typeInfo.Type is null)
                continue;

            // Check if the return type is MotionHandle
            if (typeInfo.Type.Name == "MotionHandle") {
                // Report suppression
                context.ReportSuppression(Suppression.Create(DiagnosticDescriptors.SuppressAwaitableMotionHandle, diagnostic));
            }
        }
    }
}
