using System;
using NUnit.Framework;
using Vecerdi.Extensions.UnityCore.Text;

namespace Vecerdi.Extensions.UnityCore.Tests;

[TestFixture]
public sealed class ValueStringBuilderTests {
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
}
