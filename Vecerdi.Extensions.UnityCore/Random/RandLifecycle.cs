#if UNITY_EDITOR
using UnityEngine;

namespace Vecerdi.Extensions.UnityCore.Random;

// Rand lives in the engine-free Core assembly and cannot hook play mode, so the reset between play sessions is
// driven from here. Editor only: a player starts from fresh statics, and resetting at its start would discard a
// seed set by code that ran earlier.
internal static partial class RandLifecycle {
    [OnEnteringPlayMode]
    private static void OnEnteringPlayMode() => Rand.ResetState();

    [OnExitingPlayMode]
    private static void OnExitingPlayMode() => Rand.ResetState();
}
#endif
