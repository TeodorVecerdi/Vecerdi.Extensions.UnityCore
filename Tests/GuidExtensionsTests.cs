using System;
using NUnit.Framework;
using Vecerdi.Extensions.UnityCore.Polyfills;

namespace Vecerdi.Extensions.UnityCore.Tests;

[TestFixture]
public sealed class GuidExtensionsTests {
    [Test]
    public void CreateVersion7_WithoutTimestamp_ReturnsVersion7Guid() {
        var guidText = Guid.CreateVersion7().ToString("N");

        Assert.That(guidText, Has.Length.EqualTo(32));
        Assert.That(guidText[12], Is.EqualTo('7'));
        Assert.That("89ab".Contains(char.ToLowerInvariant(guidText[16])), Is.True);
    }

    [Test]
    public void CreateVersion7_WithTimestamp_EmbedsUnixEpochMillisecondsInGuidPrefix() {
        var timestamp = new DateTimeOffset(2026, 5, 9, 18, 0, 0, TimeSpan.Zero).AddMilliseconds(321);

        var guidText = Guid.CreateVersion7(timestamp).ToString("N");
        var expectedPrefix = timestamp.ToUnixTimeMilliseconds().ToString("x12");

        Assert.That(guidText[..12], Is.EqualTo(expectedPrefix));
        Assert.That(guidText[12], Is.EqualTo('7'));
        Assert.That("89ab".Contains(char.ToLowerInvariant(guidText[16])), Is.True);
    }

    [Test]
    public void CreateVersion7_WithTimestampBeforeUnixEpoch_ThrowsArgumentOutOfRangeException() {
        var timestamp = DateTimeOffset.UnixEpoch.AddMilliseconds(-1);

        Assert.Throws<ArgumentOutOfRangeException>(() => Guid.CreateVersion7(timestamp));
    }
}
