using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Vecerdi.Extensions.UnityCore.Analyzers.Tests;

/// <summary>
/// Compiles a snippet against stand-ins for the Unity, Odin and UnityCore types the suppressors look for, runs
/// <see cref="Reporter"/>s that raise the suppressed diagnostics where the real analyzers do, then the suppressor, and
/// returns every reporter diagnostic with its suppression state.
/// </summary>
internal static class SuppressorHarness {
    private const string Stubs =
        """
        #nullable enable
        namespace UnityEngine {
            public class Object {
                public string name = "";
                public static bool operator ==(Object? x, Object? y) => ReferenceEquals(x, y);
                public static bool operator !=(Object? x, Object? y) => !(x == y);
                public override bool Equals(object? obj) => ReferenceEquals(this, obj);
                public override int GetHashCode() => 0;
            }

            public class ScriptableObject : Object { }

            [System.AttributeUsage(System.AttributeTargets.Field)]
            public sealed class SerializeField : System.Attribute { }

            [System.AttributeUsage(System.AttributeTargets.Field)]
            public sealed class SerializeReference : System.Attribute { }
        }

        namespace Sirenix.OdinInspector {
            public sealed class ShowInInspectorAttribute : System.Attribute { }
        }

        namespace Vecerdi.Extensions.UnityCore.Extensions {
            public static class ObjectExtensions {
                public static T? OrNull<T>(this T? obj) where T : class => obj;
                public static ref T? OrNull<T>(ref T? obj) where T : class => ref obj;
            }
        }
        """;

    private static readonly ImmutableArray<MetadataReference> s_References = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
        .Split(Path.PathSeparator)
        .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
        .ToImmutableArray();

    public static async Task<ImmutableArray<Diagnostic>> RunAsync(string source, DiagnosticSuppressor suppressor, params DiagnosticAnalyzer[] reporters) {
        var parseOptions = new CSharpParseOptions(LanguageVersion.Latest);
        var compilation = CSharpCompilation.Create(
            "SuppressorTest",
            [CSharpSyntaxTree.ParseText(source, parseOptions, "Test.cs"), CSharpSyntaxTree.ParseText(Stubs, parseOptions, "Stubs.cs")],
            s_References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable)
        );

        var errors = compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
        Assert.IsEmpty(errors, string.Join(Environment.NewLine, errors));

        var exceptions = new List<string>();
        var options = new CompilationWithAnalyzersOptions(
            new AnalyzerOptions([]),
            (exception, analyzer, _) => exceptions.Add($"{analyzer.GetType().Name}: {exception}"),
            concurrentAnalysis: false,
            logAnalyzerExecutionTime: false,
            reportSuppressedDiagnostics: true
        );

        var diagnostics = await compilation.WithAnalyzers([.. reporters, suppressor], options).GetAnalyzerDiagnosticsAsync();
        Assert.IsEmpty(exceptions, string.Join(Environment.NewLine, exceptions));
        return [.. diagnostics.Where(d => d.Location.SourceTree?.FilePath == "Test.cs")];
    }

    /// <summary>Whether the diagnostic on the line containing <paramref name="lineText"/> was suppressed.</summary>
    public static bool IsSuppressedOn(ImmutableArray<Diagnostic> diagnostics, string source, string lineText) {
        var lines = source.Replace("\r\n", "\n").Split('\n');
        var line = Array.FindIndex(lines, l => l.Contains(lineText, StringComparison.Ordinal));
        Assert.IsGreaterThanOrEqualTo(0, line, $"No line contains '{lineText}'.");

        var onLine = diagnostics.Where(d => d.Location.GetLineSpan().StartLinePosition.Line == line).ToList();
        Assert.HasCount(1, onLine, $"Expected one diagnostic on line {line + 1} ('{lineText}'), got: {string.Join("; ", onLine)}");
        return onLine[0].IsSuppressed;
    }
}

/// <summary>
/// Stands in for a real analyzer: raises <paramref name="id"/> on every node of the given kinds that
/// <paramref name="locate"/> picks a location for, optionally with additional locations.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
internal sealed class Reporter(string id, Func<SyntaxNode, (Location Location, Location[] Additional)?> locate, params SyntaxKind[] kinds) : DiagnosticAnalyzer {
    private readonly DiagnosticDescriptor m_Descriptor = new(id, id, id, "Test", DiagnosticSeverity.Warning, isEnabledByDefault: true);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [m_Descriptor];

    public override void Initialize(AnalysisContext context) {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(
            nodeContext => {
                if (locate(nodeContext.Node) is { } found)
                    nodeContext.ReportDiagnostic(Diagnostic.Create(m_Descriptor, found.Location, (IEnumerable<Location>)found.Additional));
            },
            kinds
        );
    }

    public static Reporter At(string id, params SyntaxKind[] kinds) => new(id, node => (node.GetLocation(), []), kinds);
}
