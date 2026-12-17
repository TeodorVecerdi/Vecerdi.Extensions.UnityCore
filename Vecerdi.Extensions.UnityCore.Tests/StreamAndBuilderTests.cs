using System;
using System.IO;
using NUnit.Framework;
using Vecerdi.Extensions.UnityCore.Text;

namespace Vecerdi.Extensions.UnityCore.Tests;

[TestFixture]
public sealed class StreamAndBuilderTests {
    [Test]
    public void ReadExactly_KeepsReading_WhenTheStreamReturnsLessThanAsked() {
        using var stream = new TrickleStream([1, 2, 3, 4, 5, 6, 7]);
        Span<byte> buffer = stackalloc byte[5];

        stream.ReadExactly(buffer);

        Assert.That(buffer.ToArray(), Is.EqualTo(new byte[] { 1, 2, 3, 4, 5 }));
        Assert.That(stream.Position, Is.EqualTo(5));
    }

    [Test]
    public void ReadExactly_PastTheEnd_Throws() {
        using var stream = new TrickleStream([1, 2, 3]);

        Assert.Throws<EndOfStreamException>(() => stream.ReadExactly(new byte[4]));
    }

    [Test]
    public void ReadExactly_OfNothing_ReadsNothing() {
        using var stream = new TrickleStream([]);

        Assert.DoesNotThrow(() => stream.ReadExactly(Span<byte>.Empty));
    }

    [Test]
    public void ABuilder_GrowsPastItsFirstBuffer_AndKeepsWhatItHad() {
        var builder = new ValueStringBuilder(stackalloc char[4]);

        builder.Append("abc");
        builder.Append('d');
        builder.Append("efghij");
        builder.Append('-', 3);
        builder.Append("klm".AsSpan());

        Assert.That(builder.Length, Is.EqualTo(16));
        Assert.That(builder.Capacity, Is.GreaterThanOrEqualTo(16));
        Assert.That(builder.ToString(), Is.EqualTo("abcdefghij---klm"));
    }

    [Test]
    public void Insert_MovesTheRestAlong_AlsoWhenItHasToGrow() {
        var builder = new ValueStringBuilder(stackalloc char[4]);
        builder.Append("held");

        builder.Insert(2, "llo wor");
        builder.Insert(0, '>', 2);

        Assert.That(builder.ToString(), Is.EqualTo(">>hello world"));
    }

    [Test]
    public void AppendSpan_ReservesSpaceToWriteInto() {
        var builder = new ValueStringBuilder(2);
        builder.Append("id:");

        var reserved = builder.AppendSpan(3);
        "042".AsSpan().CopyTo(reserved);

        Assert.That(builder.AsSpan(3).ToString(), Is.EqualTo("042"));
        Assert.That(builder.ToString(), Is.EqualTo("id:042"));
    }

    [Test]
    public void TryCopyTo_ReportsWhatItWrote_OrNothingWhenTheDestinationIsTooSmall() {
        var fits = new ValueStringBuilder(8);
        fits.Append("abc");
        var tooLong = new ValueStringBuilder(8);
        tooLong.Append("abcdef");
        var destination = new char[4]; // not stackalloc: the compiler refuses one, since the builder could keep it

        Assert.That(fits.TryCopyTo(destination, out var written), Is.True);
        Assert.That(written, Is.EqualTo(3));
        Assert.That(new string(destination, 0, 3), Is.EqualTo("abc"));
        Assert.That(tooLong.TryCopyTo(destination, out written), Is.False);
        Assert.That(written, Is.Zero);
    }

    /// <summary>A stream that hands out at most two bytes per read, as a network or pipe stream may.</summary>
    private sealed class TrickleStream(byte[] data) : MemoryStream(data) {
        public override int Read(Span<byte> buffer) => base.Read(buffer[..Math.Min(buffer.Length, 2)]);
        public override int Read(byte[] buffer, int offset, int count) => base.Read(buffer, offset, Math.Min(count, 2));
    }
}
