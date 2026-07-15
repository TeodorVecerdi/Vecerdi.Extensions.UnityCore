using System.Diagnostics.CodeAnalysis;
using NUnit.Framework;
using UnityEngine.TestTools.Constraints;
using Vecerdi.Extensions.UnityCore.Random;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Vecerdi.Extensions.UnityCore.Tests;

[TestFixture]
[SuppressMessage("ReSharper", "AccessToStaticMemberViaDerivedType")]
public sealed class RandomHashTests {
    // Reference values from an independent transcription of the RandomHash mixing scheme.
    [Test]
    public void Hash_Index_MatchesReferenceVectors() {
        Assert.That(RandomHash.Hash(0UL, 0UL), Is.EqualTo(0x0000000000000000UL));
        Assert.That(RandomHash.Hash(0UL, 1UL), Is.EqualTo(0xE220A8397B1DCDAFUL));
        Assert.That(RandomHash.Hash(12345UL, 67890UL), Is.EqualTo(0x78AF2D9C2E6CFD10UL));
    }

    [Test]
    public void Hash_2D_MatchesReferenceVectors() {
        Assert.That(RandomHash.Hash(0UL, 0, 0), Is.EqualTo(0x0000000000000000UL));
        Assert.That(RandomHash.Hash(1UL, 2, 3), Is.EqualTo(0xB0D2CE7066E06F78UL));
        Assert.That(RandomHash.Hash(7UL, -5, 9), Is.EqualTo(0xAE1DA80498453F50UL)); // negative coordinate
    }

    [Test]
    public void Hash_3D_MatchesReferenceVectors() {
        Assert.That(RandomHash.Hash(1UL, 2, 3, 4), Is.EqualTo(0x5DF72FB8668CD10CUL));
    }

    [Test]
    public void Hash_FloatOverload_ReinterpretsBits() {
        Assert.That(RandomHash.Hash(0UL, 1.5f, -2.5f), Is.EqualTo(0xDDFF6AA400DE0589UL));
    }

    [Test]
    public void Hash_IsPure_OrderIndependentAndRepeatable() {
        var a = RandomHash.Hash(5UL, 10, 20);
        var b = RandomHash.Hash(9UL, 30, 40);

        // Interleaving and reordering the calls yields identical results.
        Assert.That(RandomHash.Hash(9UL, 30, 40), Is.EqualTo(b));
        Assert.That(RandomHash.Hash(5UL, 10, 20), Is.EqualTo(a));
    }

    [Test]
    public void Hash_AdjacentIndices_AreWellSeparated() {
        // Avalanche: adjacent indices must be uncorrelated (differ in many bits), not sequential.
        var h0 = RandomHash.Hash(123UL, 1000UL);
        var h1 = RandomHash.Hash(123UL, 1001UL);
        Assert.That(PopCount(h0 ^ h1), Is.GreaterThan(16)); // ~32 expected for independent outputs
    }

    [Test]
    public void Hash_AdjacentCoordinates_AreWellSeparated() {
        var h0 = RandomHash.Hash(42UL, 10, 10);
        var h1 = RandomHash.Hash(42UL, 10, 11);
        Assert.That(PopCount(h0 ^ h1), Is.GreaterThan(16));
    }

    [Test]
    public void Hash_NegativeZeroFloat_HashesAsPositiveZero() {
        Assert.That(RandomHash.Hash(42UL, -0.0f, -0.0f), Is.EqualTo(RandomHash.Hash(42UL, 0.0f, 0.0f)));
        Assert.That(RandomHash.Hash(42UL, -0.0f, -0.0f, -0.0f), Is.EqualTo(RandomHash.Hash(42UL, 0.0f, 0.0f, 0.0f)));
    }

    [Test]
    public void Hash_DoesNotAllocate() {
        TestDelegate act = () => {
            for (var i = 0UL; i < 64UL; i++) {
                RandomHash.Hash(1UL, i);
            }
        };

        act();
        Assert.That(act, Is.Not.AllocatingGCMemory());
    }

    private static int PopCount(ulong value) {
        var count = 0;
        while (value != 0UL) {
            count++;
            value &= value - 1UL;
        }

        return count;
    }
}
