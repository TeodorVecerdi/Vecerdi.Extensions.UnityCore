using Sirenix.OdinInspector;
using UnityEngine;

namespace Vecerdi.Extensions.UnityCore.Editor.MenuItems;

/// <summary>
/// Configuration for assembly compilation settings.
/// Create an instance via Assets > Create > Vecerdi.Extensions > Compilation Configuration.
/// </summary>
[CreateAssetMenu(fileName = "CompilationConfiguration", menuName = "Vecerdi.Extensions/Compilation Configuration", order = -1000)]
public sealed class CompilationConfiguration : ScriptableObject {
    [InfoBox("<b>First Party Assembly Prefixes</b>\nAssembly name prefixes that should be treated as first-party assemblies when using the \"Configure Assembly Definition(s)\" menu item.")]
    [PropertyOrder(0)]
    [SerializeField]
    private List<string> m_FirstPartyPrefixes = ["Vecerdi."];

    [PropertySpace(12)]
    [InfoBox(
        """
        <b>Compiler Configuration (csc.rsp)</b>
        • <b>File</b> mode allows you to reference an existing file that will be copied to the target location and renamed to 'csc.rsp'
        • <b>Inline</b> mode allows you to specify the desired contents directly, in which case a csc.rsp file will be created with your chosen content
        """)]
    [CustomValueDrawer(nameof(DontDraw)), ShowInInspector, EnableGUI]
    [PropertyOrder(1)]
    private static bool Dummy => true;

    [Title("First Party"), PropertySpace(-6)]
    [EnumToggleButtons, SerializeField, LabelText("Mode")]
    [PropertyOrder(2)]
    private CscMode m_FirstPartyCscMode = CscMode.File;
    [FilePath(RequireExistingPath = true), SerializeField, ShowIf(nameof(m_FirstPartyCscMode), CscMode.File), LabelText("Path")]
    [PropertyOrder(3)]
    private string m_FirstPartyCscPath = "";
    [Required, SerializeField, ShowIf(nameof(m_FirstPartyCscMode), CscMode.Inline), LabelText("Content")]
    [PropertyOrder(4)]
    private string m_FirstPartyCscContent = "-nullable:enable -warnaserror";

    [Title("Third Party")]
    [EnumToggleButtons, SerializeField, LabelText("Mode")]
    [PropertyOrder(5)]
    private CscMode m_ThirdPartyCscMode = CscMode.File;
    [FilePath(RequireExistingPath = true), SerializeField, ShowIf(nameof(m_ThirdPartyCscMode), CscMode.File), LabelText("Path")]
    [PropertyOrder(6)]
    private string m_ThirdPartyCscPath = "";
    [Required, SerializeField, ShowIf(nameof(m_ThirdPartyCscMode), CscMode.Inline), LabelText("Content")]
    [PropertyOrder(7)]
    private string m_ThirdPartyCscContent = "-nullable:enable";

    public List<string> FirstPartyPrefixes => m_FirstPartyPrefixes;
    public CscMode FirstPartyCscMode => m_FirstPartyCscMode;
    public string FirstPartyCscPath => m_FirstPartyCscPath;
    public string FirstPartyCscContent => m_FirstPartyCscContent;
    public CscMode ThirdPartyCscMode => m_ThirdPartyCscMode;
    public string ThirdPartyCscPath => m_ThirdPartyCscPath;
    public string ThirdPartyCscContent => m_ThirdPartyCscContent;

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
            if (assemblyName.StartsWith(prefix, StringComparison.Ordinal)) {
                return true;
            }
        }

        return false;
    }

    public enum CscMode {
        File,
        Inline,
    }

    private static bool DontDraw(bool value, GUIContent label) => value;
}
