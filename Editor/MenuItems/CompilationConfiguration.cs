using UnityEngine;

namespace Vecerdi.Extensions.UnityCore.Editor.MenuItems;

/// <summary>
/// Configuration for assembly compilation settings.
/// Create an instance via Assets > Create > Vecerdi.Extensions > Compilation Configuration.
/// </summary>
[CreateAssetMenu(fileName = "CompilationConfiguration", menuName = "Vecerdi.Extensions/Compilation Configuration", order = -1000)]
public sealed class CompilationConfiguration : ScriptableObject {
    [Tooltip("Assembly name prefixes that should be treated as first-party assemblies")]
    [SerializeField]
    private List<string> m_FirstPartyPrefixes = ["Vecerdi."];

    /// <summary>
    /// Gets the configured first-party assembly prefixes.
    /// </summary>
    public List<string> FirstPartyPrefixes => m_FirstPartyPrefixes;

    /// <summary>
    /// Determines if the given assembly name should be treated as a first-party assembly.
    /// </summary>
    /// <param name="assemblyName">The assembly name to check</param>
    /// <returns>True if the assembly is considered first-party, false otherwise</returns>
    public bool IsFirstPartyAssembly(string assemblyName) {
        if (string.IsNullOrEmpty(assemblyName)) {
            return false;
        }

        foreach (var prefix in m_FirstPartyPrefixes) {
            if (assemblyName.StartsWith(prefix)) {
                return true;
            }
        }

        return false;
    }
}
