using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Vecerdi.Extensions.UnityCore.Tests;

/// <summary>Asserts that a delegate makes no GC allocations.</summary>
internal static class AllocationAssert {
    /// <summary>
    /// Runs <paramref name="act"/>, then the measurement itself, once without asserting before the asserted measurement.
    /// On CoreCLR the first allocation measurement after a code reload also counts allocations the runtime makes for code
    /// that runs for the first time, whichever test measures first, so calling <paramref name="act"/> once is not enough.
    /// </summary>
    public static void DoesNotAllocate(TestDelegate act) {
        act();
        _ = new AllocatingGCMemoryConstraint().ApplyTo(act);
        Assert.That(act, Is.Not.AllocatingGCMemory());
    }
}
