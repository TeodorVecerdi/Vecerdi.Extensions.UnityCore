using Vecerdi.Extensions.API;

namespace Vecerdi.Extensions.UnityCore.Analyzers.Tests;

[TestClass]
public static class FrameworkSources {
    public static (string Name, string Content)[] Sources => s_Sources ?? throw new InvalidOperationException("Framework sources not initialized.");
    private static (string Name, string Content)[]? s_Sources;

    [AssemblyInitialize]
    public static void Initialize(TestContext context) {
        s_Sources = [..AnalyzerFrameworkSourcesHelper.GetFrameworkSourcePaths().Select(f => (Path.GetFileName(f), File.ReadAllText(f)))];
    }
}
