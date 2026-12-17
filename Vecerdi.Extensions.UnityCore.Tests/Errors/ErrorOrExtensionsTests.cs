using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using Vecerdi.Extensions.UnityCore.Errors;
using Vecerdi.Extensions.UnityCore.Extensions;

namespace Vecerdi.Extensions.UnityCore.Tests.Errors;

/// <summary>Map, Discard, Upcast and Unwrap, on a result and on a task of one.</summary>
[TestFixture]
public sealed class ErrorOrExtensionsTests {
    private readonly Error m_Error = Error.Failure("nope", new InvalidOperationException("cause"));

    [Test]
    public void Map_OnAValue_ConvertsIt() {
        ErrorOr<int> result = 21;

        var mapped = result.Map(value => (value * 2).ToString());

        Assert.That(mapped.Value, Is.EqualTo("42"));
    }

    [Test]
    public void Map_OnAnError_PassesItThrough_WithoutCallingTheFunction() {
        ErrorOr<int> result = m_Error;
        var calls = 0;

        var mapped = result.Map(value => {
            calls++;
            return value.ToString();
        });

        Assert.That(mapped.Error, Is.SameAs(m_Error));
        Assert.That(calls, Is.Zero);
    }

    [Test]
    public void Discard_KeepsTheError_AndDropsTheValue() {
        ErrorOr<int> value = 3;
        ErrorOr<int> error = m_Error;

        Assert.That(value.Discard().IsError, Is.False);
        Assert.That(error.Discard().Error, Is.SameAs(m_Error));
    }

    [Test]
    public void Upcast_KeepsTheSameObject_UnderTheBaseType() {
        var list = new List<int> { 1, 2 };
        ErrorOr<List<int>> value = list;
        ErrorOr<List<int>> error = m_Error;

        Assert.That(value.Upcast<List<int>, IReadOnlyList<int>>().Value, Is.SameAs(list));
        Assert.That(error.Upcast<List<int>, IReadOnlyList<int>>().Error, Is.SameAs(m_Error));
    }

    [Test]
    public void Unwrap_ReturnsTheValue_OrThrowsWithTheErrorsException() {
        ErrorOr<int> value = 5;
        ErrorOr<int> error = m_Error;

        Assert.That(value.Unwrap(), Is.EqualTo(5));
        var thrown = Assert.Throws<InvalidOperationException>(() => error.Unwrap())!;
        Assert.That(thrown.Message, Does.Contain("nope"));
        Assert.That(thrown.InnerException, Is.SameAs(m_Error.Exception));
    }

    [Test]
    public void Unwrap_OnAVoidResult_ThrowsOnlyForAnError() {
        Assert.DoesNotThrow(() => ErrorOrVoid.Success.Unwrap());
        Assert.Throws<InvalidOperationException>(() => m_Error.OrVoid().Unwrap());
    }

    [Test]
    public async Task Map_OnATask_ConvertsTheValue_WithASyncOrAnAsyncFunction() {
        var sync = await Result(21).Map(value => value * 2);
        var asynchronous = await Result(21).Map(async value => {
            await UniTask.Yield();
            return value * 2;
        });

        Assert.That(sync.Value, Is.EqualTo(42));
        Assert.That(asynchronous.Value, Is.EqualTo(42));
    }

    [Test]
    public async Task Map_OnATaskWithAnError_PassesItThrough_WithoutCallingEitherFunction() {
        var calls = 0;

        var sync = await Failed<int>().Map(value => {
            calls++;
            return value;
        });
        var asynchronous = await Failed<int>().Map(value => {
            calls++;
            return UniTask.FromResult(value);
        });

        Assert.That(sync.Error, Is.SameAs(m_Error));
        Assert.That(asynchronous.Error, Is.SameAs(m_Error));
        Assert.That(calls, Is.Zero);
    }

    [Test]
    public async Task Discard_OnATask_KeepsTheError_AndDropsTheValue() {
        Assert.That((await Result(3).Discard()).IsError, Is.False);
        Assert.That((await Failed<int>().Discard()).Error, Is.SameAs(m_Error));
    }

    [Test]
    public async Task Unwrap_OnATask_ReturnsTheValue_OrThrowsWithTheErrorsException() {
        Assert.That(await Result(5).Unwrap(), Is.EqualTo(5));

        try {
            await Failed<int>().Unwrap();
            Assert.Fail("Expected InvalidOperationException.");
        } catch (InvalidOperationException e) {
            Assert.That(e.InnerException, Is.SameAs(m_Error.Exception));
        }
    }

    private static async UniTask<ErrorOr<T>> Result<T>(T value) {
        await UniTask.Yield();
        return value;
    }

    private async UniTask<ErrorOr<T>> Failed<T>() {
        await UniTask.Yield();
        return m_Error;
    }
}
