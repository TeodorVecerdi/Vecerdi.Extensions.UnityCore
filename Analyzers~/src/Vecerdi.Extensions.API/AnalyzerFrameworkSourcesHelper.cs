using System.Runtime.CompilerServices;

namespace Vecerdi.Extensions.API;

public static class AnalyzerFrameworkSourcesHelper {
    public static IEnumerable<string> GetFrameworkSourcePaths() {
        var thisFilePath = GetThisFilePath();
        var thisFileName = Path.GetFileName(thisFilePath);
        var projectRoot = Path.GetDirectoryName(thisFilePath)!;

        return Directory.EnumerateFiles(projectRoot, "*.cs", SearchOption.TopDirectoryOnly)
            .Where(f => Path.GetFileName(f) != thisFileName);
    }

    private static string GetThisFilePath([CallerFilePath] string path = "") => path;
}
