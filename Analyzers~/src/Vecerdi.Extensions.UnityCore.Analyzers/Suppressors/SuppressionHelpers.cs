using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Vecerdi.Extensions.UnityCore.Analyzers;

/// <summary>
/// Shared pieces of the suppressors. They look at every source location a diagnostic carries, primary and additional,
/// so they don't depend on exactly which node the suppressed analyzer reports on.
/// </summary>
internal static class SuppressionHelpers {
    public const string SerializeFieldAttribute = "UnityEngine.SerializeField";
    public const string SerializeReferenceAttribute = "UnityEngine.SerializeReference";
    public const string ShowInInspectorAttribute = "Sirenix.OdinInspector.ShowInInspectorAttribute";

    public static IEnumerable<Location> SourceLocations(Diagnostic diagnostic) {
        if (diagnostic.Location.IsInSource)
            yield return diagnostic.Location;

        foreach (var location in diagnostic.AdditionalLocations) {
            if (location.IsInSource)
                yield return location;
        }
    }

    public static SyntaxNode? FindNode(Location location, CancellationToken cancellationToken) {
        return location.SourceTree?.GetRoot(cancellationToken).FindNode(location.SourceSpan, getInnermostNodeForTie: true);
    }

    /// <summary>Whether <paramref name="type"/> is <c>UnityEngine.Object</c> or derives from it.</summary>
    public static bool IsUnityObject(ITypeSymbol? type) {
        for (var current = type; current != null; current = current.BaseType) {
            if (current is { Name: "Object", ContainingNamespace: { Name: "UnityEngine", ContainingNamespace.IsGlobalNamespace: true } })
                return true;
        }

        return false;
    }

    public static bool HasAttribute(ISymbol symbol, string attributeFullName) {
        foreach (var attribute in symbol.GetAttributes()) {
            if (attribute.AttributeClass?.ToDisplayString() == attributeFullName)
                return true;
        }

        return false;
    }

    /// <summary>The field, property, method or event declared at or around <paramref name="node"/>.</summary>
    public static ISymbol? DeclaredMember(SemanticModel semanticModel, SyntaxNode node, CancellationToken cancellationToken) {
        foreach (var candidate in node.AncestorsAndSelf()) {
            switch (candidate) {
                case VariableDeclaratorSyntax or PropertyDeclarationSyntax or MethodDeclarationSyntax or EventDeclarationSyntax:
                    return semanticModel.GetDeclaredSymbol(candidate, cancellationToken);
                case FieldDeclarationSyntax { Declaration.Variables.Count: 1 } field:
                    return semanticModel.GetDeclaredSymbol(field.Declaration.Variables[0], cancellationToken);
                case BaseTypeDeclarationSyntax:
                    return null;
            }
        }

        return null;
    }

    public static ExpressionSyntax WithoutParentheses(ExpressionSyntax expression) {
        while (expression is ParenthesizedExpressionSyntax parenthesized)
            expression = parenthesized.Expression;

        return expression;
    }
}
