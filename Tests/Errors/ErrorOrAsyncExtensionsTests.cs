using System;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using Vecerdi.Extensions.UnityCore.Errors;
using Vecerdi.Extensions.UnityCore.Extensions;

namespace Vecerdi.Extensions.UnityCore.Tests.Errors;

[TestFixture]
public sealed class ErrorOrAsyncExtensionsTests {
    [Test]
    public async Task WrapExceptions_WhenTheTaskSucceeds_ReturnsItsValue() {
        var result = await Succeed(7).WrapExceptions();

        Assert.That(result.HasValue, Is.True);
        Assert.That(result.Value, Is.EqualTo(7));
    }

    [Test]
    public async Task WrapExceptions_WhenTheTaskThrows_ReturnsAnUnexpectedErrorWithTheException() {
        var exception = new InvalidOperationException("broken");

        var result = await Throw<int>(exception).WrapExceptions();

        Assert.That(result.TryGetError(out var error), Is.True);
        Assert.That(error!.Code, Is.EqualTo(CommonErrorCodes.Unexpected));
        Assert.That(error.Description, Is.EqualTo("broken"));
        Assert.That(error.Exception, Is.SameAs(exception));
    }

    [Test]
    public async Task WrapExceptions_WhenTheTaskIsCancelled_ReturnsACancelledError() {
        var result = await Throw<int>(new OperationCanceledException("stopped")).WrapExceptions();

        Assert.That(result.TryGetError(out var error), Is.True);
        Assert.That(error!.Code, Is.EqualTo(CommonErrorCodes.Cancelled));
        // UniTask turns a thrown OperationCanceledException into a cancelled task and throws a new one when the
        // task is awaited, so the instance differs.
        Assert.That(error.Exception, Is.InstanceOf<OperationCanceledException>());
    }

    [Test]
    public async Task WrapExceptions_OnATaskWithNoResult_ReportsCancellationTheSameWay() {
        var result = await ThrowWithNoResult(new OperationCanceledException()).WrapExceptions();

        Assert.That(result.TryGetError(out var error), Is.True);
        Assert.That(error!.Code, Is.EqualTo(CommonErrorCodes.Cancelled));
    }

    [Test]
    public async Task WrapExceptions_OnATaskThatReturnsAResult_KeepsOneLevelOfResult() {
        // The type of each variable is the assertion: ErrorOr<int>, not ErrorOr<ErrorOr<int>>.
        ErrorOr<int> value = await Succeed<ErrorOr<int>>(7).WrapExceptions();
        ErrorOr<int> passedThrough = await Succeed<ErrorOr<int>>(Error.NotFound("missing")).WrapExceptions();
        ErrorOr<int> thrown = await Throw<ErrorOr<int>>(new InvalidOperationException("broken")).WrapExceptions();

        Assert.That(value.Value, Is.EqualTo(7));
        Assert.That(passedThrough.Error!.Code, Is.EqualTo(CommonErrorCodes.NotFound));
        Assert.That(thrown.Error!.Code, Is.EqualTo(CommonErrorCodes.Unexpected));
    }

    private static async UniTask<T> Succeed<T>(T value) {
        await UniTask.CompletedTask;
        return value;
    }

    private static async UniTask<T> Throw<T>(Exception exception) {
        await UniTask.CompletedTask;
        throw exception;
    }

    private static async UniTask ThrowWithNoResult(Exception exception) {
        await UniTask.CompletedTask;
        throw exception;
    }
}
