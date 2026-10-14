namespace Vecerdi.Extensions.UnityCore.Analyzers.Tests;

public static class SourceHelpers {
    public static string NormalizeLineEndings(string input) {
        return input.Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
    }
}
