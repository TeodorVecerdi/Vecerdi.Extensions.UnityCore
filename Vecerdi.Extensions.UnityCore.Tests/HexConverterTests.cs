using System;
using System.Linq;
using NUnit.Framework;

namespace Vecerdi.Extensions.UnityCore.Tests;

[TestFixture]
public sealed class HexConverterTests {
    [Test]
    public void ToString_WithUpperAndLowerCasing_ReturnsExpectedText() {
        var bytes = new byte[] { 0x00, 0x0A, 0x1F, 0xFF };

        Assert.That(HexConverter.ToString(bytes, HexConverter.Casing.Upper), Is.EqualTo("000A1FFF"));
        Assert.That(HexConverter.ToString(bytes, HexConverter.Casing.Lower), Is.EqualTo("000a1fff"));
    }

    [Test]
    public void FromHexString_WithEmptyInput_ReturnsEmptyArray() {
        Assert.That(HexConverter.FromHexString(string.Empty), Is.Empty);
    }

    [Test]
    public void FromHexString_WithOddLength_ThrowsFormatException() {
        Assert.Throws<FormatException>(() => HexConverter.FromHexString("ABC"));
    }

    [Test]
    public void FromHexString_WithInvalidCharacter_ThrowsFormatException() {
        Assert.Throws<FormatException>(() => HexConverter.FromHexString("0X"));
    }

    [Test]
    public void FromHexString_RoundTripsShortInput() {
        var bytes = new byte[] { 0x00, 0x01, 0x0F, 0x10, 0xAB, 0xFF };

        var roundTrip = HexConverter.FromHexString(HexConverter.ToString(bytes, HexConverter.Casing.Upper));

        Assert.That(roundTrip, Is.EqualTo(bytes));
    }

    [Test]
    public void FromHexString_RoundTripsLongInput() {
        var bytes = Enumerable.Range(0, 17).Select(static i => (byte)i).ToArray();

        var roundTrip = HexConverter.FromHexString(HexConverter.ToString(bytes, HexConverter.Casing.Lower));

        Assert.That(roundTrip, Is.EqualTo(bytes));
    }

    [Test]
    public void TryConvertFromHexString_WithMixedCaseInput_ReturnsDecodedBytes() {
        var bytes = new byte[2];

        var success = HexConverter.TryConvertFromHexString("aF3b".AsSpan(), bytes);

        Assert.That(success, Is.True);
        Assert.That(bytes, Is.EqualTo(new byte[] { 0xAF, 0x3B }));
    }

    [Test]
    public void TryConvertFromHexString_WithInvalidCharacterAfterValidPair_ReturnsFalseAndKeepsDecodedPrefix() {
        var bytes = new byte[] { 0xFF, 0xFF };

        var success = HexConverter.TryConvertFromHexString("0AG0".AsSpan(), bytes);

        Assert.That(success, Is.False);
        Assert.That(bytes[0], Is.EqualTo(0x0A));
        Assert.That(bytes[1], Is.EqualTo(0xFF));
    }
}
