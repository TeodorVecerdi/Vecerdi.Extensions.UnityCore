using UnityEngine;
using UnityEngine.Rendering;

namespace Vecerdi.Extensions.UnityCore.Hacks;

file static class RenderingDebugManagerDisabler {
    [RuntimeInitializeOnLoadMethod]
    private static void Run() => DebugManager.instance.enableRuntimeUI = false;
}
