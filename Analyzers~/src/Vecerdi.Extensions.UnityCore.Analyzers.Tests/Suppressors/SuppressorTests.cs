using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Vecerdi.Extensions.UnityCore.Analyzers.Tests;

[TestClass]
public class UnityObjectNullCheckSuppressorTests {
    private const string Source =
        """
        using UnityEngine;

        public class Theme {
            public void UnityEquals(ScriptableObject slot) {
                if (slot == null) throw new System.ArgumentNullException(nameof(slot));
            }

            public void UnityEqualsReversed(ScriptableObject slot) {
                if (null == slot) throw new System.ArgumentNullException(nameof(slot));
            }

            public void IsNull(ScriptableObject slot) {
                if (slot is null) throw new System.ArgumentNullException(nameof(slot));
            }

            public void PlainReference(string text) {
                if (text == null) throw new System.ArgumentNullException(nameof(text));
            }
        }
        """;

    [TestMethod]
    public async Task OnTheIfStatement() {
        var diagnostics = await SuppressorHarness.RunAsync(Source, new UnityObjectNullCheckSuppressor(), Reporter.At("CA1510", SyntaxKind.IfStatement));
        AssertExpected(diagnostics);
    }

    [TestMethod]
    public async Task OnTheThrowStatement() {
        var diagnostics = await SuppressorHarness.RunAsync(Source, new UnityObjectNullCheckSuppressor(), Reporter.At("CA1510", SyntaxKind.ThrowStatement));
        AssertExpected(diagnostics);
    }

    private static void AssertExpected(System.Collections.Immutable.ImmutableArray<Diagnostic> diagnostics) {
        Assert.IsTrue(SuppressorHarness.IsSuppressedOn(diagnostics, Source, "if (slot == null)"));
        Assert.IsTrue(SuppressorHarness.IsSuppressedOn(diagnostics, Source, "if (null == slot)"));
        Assert.IsFalse(SuppressorHarness.IsSuppressedOn(diagnostics, Source, "if (slot is null)"));
        Assert.IsFalse(SuppressorHarness.IsSuppressedOn(diagnostics, Source, "if (text == null)"));
    }
}

[TestClass]
public class SerializedFieldAutoPropertySuppressorTests {
    private const string Source =
        """
        using UnityEngine;

        public class Settings {
            [SerializeField] private int m_Serialized;
            [SerializeReference] private object? m_Referenced;
            private int m_Plain;

            public int Serialized => m_Serialized;
            public object? Referenced => m_Referenced;
            public int Plain => m_Plain;
        }
        """;

    [TestMethod]
    public async Task OnTheField() {
        var reporter = Reporter.At("IDE0032", SyntaxKind.VariableDeclarator);
        var diagnostics = await SuppressorHarness.RunAsync(Source, new SerializedFieldAutoPropertySuppressor(), reporter);
        Assert.IsTrue(SuppressorHarness.IsSuppressedOn(diagnostics, Source, "private int m_Serialized;"));
        Assert.IsTrue(SuppressorHarness.IsSuppressedOn(diagnostics, Source, "private object? m_Referenced;"));
        Assert.IsFalse(SuppressorHarness.IsSuppressedOn(diagnostics, Source, "private int m_Plain;"));
    }

    [TestMethod]
    public async Task OnThePropertyAlone() {
        var reporter = new Reporter("IDE0032", node => (((PropertyDeclarationSyntax)node).Identifier.GetLocation(), []), SyntaxKind.PropertyDeclaration);
        var diagnostics = await SuppressorHarness.RunAsync(Source, new SerializedFieldAutoPropertySuppressor(), reporter);
        Assert.IsTrue(SuppressorHarness.IsSuppressedOn(diagnostics, Source, "public int Serialized =>"));
        Assert.IsTrue(SuppressorHarness.IsSuppressedOn(diagnostics, Source, "public object? Referenced =>"));
        Assert.IsFalse(SuppressorHarness.IsSuppressedOn(diagnostics, Source, "public int Plain =>"));
    }
}

[TestClass]
public class OrNullSuppressorTests {
    private const string Source =
        """
        using UnityEngine;
        using Vecerdi.Extensions.UnityCore.Extensions;

        public class Layout {
            private ScriptableObject? m_Cached;

            public bool PatternOrNull(ScriptableObject? asset) => asset.OrNull() is not null;
            public bool PatternPlain(ScriptableObject? asset) => asset is not null;

            public ScriptableObject? CoalesceOrNull(ScriptableObject? asset, ScriptableObject fallback) => asset.OrNull() ?? fallback;
            public ScriptableObject? CoalescePlain(ScriptableObject? asset, ScriptableObject fallback) => asset ?? fallback;

            public string? PropagateOrNull(ScriptableObject? asset) => asset.OrNull()?.name;
            public string? PropagatePlain(ScriptableObject? asset) => asset?.name;

            public ScriptableObject AssignOrNull(ScriptableObject value) => ObjectExtensions.OrNull(ref m_Cached) ??= value;
            public ScriptableObject AssignPlain(ScriptableObject value) => m_Cached ??= value;

            public bool PatternOtherOrNull(ScriptableObject? asset) => Other.OrNull(asset) is not null;
        }

        public static class Other {
            public static T? OrNull<T>(T? value) where T : class => value;
        }
        """;

    [TestMethod]
    public async Task PatternMatching() {
        var diagnostics = await SuppressorHarness.RunAsync(Source, new OrNullSuppressor(), Reporter.At("UNT0029", SyntaxKind.IsPatternExpression));
        Assert.IsTrue(SuppressorHarness.IsSuppressedOn(diagnostics, Source, "PatternOrNull("));
        Assert.IsFalse(SuppressorHarness.IsSuppressedOn(diagnostics, Source, "PatternPlain("));
        Assert.IsFalse(SuppressorHarness.IsSuppressedOn(diagnostics, Source, "PatternOtherOrNull("));
    }

    [TestMethod]
    public async Task Coalescing() {
        var diagnostics = await SuppressorHarness.RunAsync(Source, new OrNullSuppressor(), Reporter.At("UNT0007", SyntaxKind.CoalesceExpression));
        Assert.IsTrue(SuppressorHarness.IsSuppressedOn(diagnostics, Source, "CoalesceOrNull("));
        Assert.IsFalse(SuppressorHarness.IsSuppressedOn(diagnostics, Source, "CoalescePlain("));
    }

    [TestMethod]
    public async Task Propagation() {
        var diagnostics = await SuppressorHarness.RunAsync(Source, new OrNullSuppressor(), Reporter.At("UNT0008", SyntaxKind.ConditionalAccessExpression));
        Assert.IsTrue(SuppressorHarness.IsSuppressedOn(diagnostics, Source, "PropagateOrNull("));
        Assert.IsFalse(SuppressorHarness.IsSuppressedOn(diagnostics, Source, "PropagatePlain("));
    }

    [TestMethod]
    public async Task CoalescingAssignment() {
        var diagnostics = await SuppressorHarness.RunAsync(Source, new OrNullSuppressor(), Reporter.At("UNT0023", SyntaxKind.CoalesceAssignmentExpression));
        Assert.IsTrue(SuppressorHarness.IsSuppressedOn(diagnostics, Source, "AssignOrNull("));
        Assert.IsFalse(SuppressorHarness.IsSuppressedOn(diagnostics, Source, "AssignPlain("));
    }

    [TestMethod]
    public async Task OnTheOperandAlone() {
        // An analyzer that reports on the invocation rather than the whole expression.
        var reporter = new Reporter("UNT0029", node => node.Parent is IsPatternExpressionSyntax ? (node.GetLocation(), []) : null, SyntaxKind.InvocationExpression);
        var diagnostics = await SuppressorHarness.RunAsync(Source, new OrNullSuppressor(), reporter);
        Assert.IsTrue(SuppressorHarness.IsSuppressedOn(diagnostics, Source, "PatternOrNull("));
        Assert.IsFalse(SuppressorHarness.IsSuppressedOn(diagnostics, Source, "PatternOtherOrNull("));
    }
}

[TestClass]
public class ShowInInspectorSuppressorTests {
    private const string Source =
        """
        using Sirenix.OdinInspector;

        public class Inspector {
            [ShowInInspector] private bool m_Shown;
            private bool m_Hidden;

            [ShowInInspector] private string ShownLabel => "Inherit";
            private string HiddenLabel => "Inherit";
        }
        """;

    [TestMethod]
    public async Task MarkStatic() {
        var reporter = new Reporter("CA1822", node => (((PropertyDeclarationSyntax)node).Identifier.GetLocation(), []), SyntaxKind.PropertyDeclaration);
        var diagnostics = await SuppressorHarness.RunAsync(Source, new ShowInInspectorSuppressor(), reporter);
        Assert.IsTrue(SuppressorHarness.IsSuppressedOn(diagnostics, Source, "ShownLabel =>"));
        Assert.IsFalse(SuppressorHarness.IsSuppressedOn(diagnostics, Source, "HiddenLabel =>"));
    }

    [TestMethod]
    [DataRow("IDE0044")]
    [DataRow("CA1823")]
    public async Task Fields(string id) {
        var reporter = new Reporter(id, node => (((VariableDeclaratorSyntax)node).Identifier.GetLocation(), []), SyntaxKind.VariableDeclarator);
        var diagnostics = await SuppressorHarness.RunAsync(Source, new ShowInInspectorSuppressor(), reporter);
        Assert.IsTrue(SuppressorHarness.IsSuppressedOn(diagnostics, Source, "m_Shown;"));
        Assert.IsFalse(SuppressorHarness.IsSuppressedOn(diagnostics, Source, "m_Hidden;"));
    }
}
