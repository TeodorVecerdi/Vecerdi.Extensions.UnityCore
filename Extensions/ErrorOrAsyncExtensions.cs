using Vecerdi.Extensions.UnityCore.Errors;

namespace Vecerdi.Extensions.UnityCore.Extensions;

public static class ErrorOrAsyncExtensions {
    public static async UniTask<T> Unwrap<T>(this UniTask<ErrorOr<T>> task) {
        var result = await task;
        if (result.TryGetError(out var error)) {
            throw new InvalidOperationException($"Called Unwrap on a task that contains an error: {error}", error.Exception);
        }

        return result.Value!;
    }

    public static async UniTask Unwrap(this UniTask<ErrorOrVoid> task) {
        var result = await task;
        if (result.TryGetError(out var error)) {
            throw new InvalidOperationException($"Called Unwrap on a task that contains an error: {error}", error.Exception);
        }
    }

    public static async UniTask<ErrorOrVoid> Discard<T>(this UniTask<ErrorOr<T>> task) {
        var result = await task;
        return result.TryGetError(out var error) ? error : ErrorOrVoid.Success;
    }

    /// <summary>
    /// Awaits the task and returns what it throws as an error: <see cref="Error.Cancelled(string, ErrorLevel, Exception?)"/>
    /// for an <see cref="OperationCanceledException"/>, <see cref="Error.Unexpected(string, ErrorLevel, Exception?)"/>
    /// for anything else. The exception is kept in <see cref="Error.Exception"/>.
    /// </summary>
    public static async UniTask<ErrorOrVoid> WrapExceptions(this UniTask task) {
        try {
            await task;
            return ErrorOrVoid.Success;
        } catch (Exception e) {
            return ToError(e);
        }
    }

    /// <inheritdoc cref="WrapExceptions(UniTask)"/>
    public static async UniTask<ErrorOrVoid> WrapExceptions(this UniTask<ErrorOrVoid> task) {
        try {
            return await task;
        } catch (Exception e) {
            return ToError(e);
        }
    }

    /// <inheritdoc cref="WrapExceptions(UniTask)"/>
    public static async UniTask<ErrorOr<T>> WrapExceptions<T>(this UniTask<T> task) {
        try {
            return await task;
        } catch (Exception e) {
            return ToError(e);
        }
    }

    /// <summary>
    /// Does the same for a task that already returns a result: the result is passed through, and an exception
    /// becomes the result's error.
    /// </summary>
    public static async UniTask<ErrorOr<T>> WrapExceptions<T>(this UniTask<ErrorOr<T>> task) {
        try {
            return await task;
        } catch (Exception e) {
            return ToError(e);
        }
    }

    private static Error ToError(Exception exception) {
        return exception is OperationCanceledException
            ? Error.Cancelled(exception.Message, exception: exception)
            : Error.Unexpected(exception.Message, exception: exception);
    }

    public static async UniTask<ErrorOr<TResult>> Map<T, TResult>(this UniTask<ErrorOr<T>> resultTask, Func<T, TResult> mapFunc) {
        var result = await resultTask;
        if (result.TryGetError(out var error)) {
            return error;
        }

        return mapFunc(result.Value);
    }

    public static async UniTask<ErrorOr<TResult>> Map<T, TResult>(this UniTask<ErrorOr<T>> resultTask, Func<T, UniTask<TResult>> mapFunc) {
        var result = await resultTask;
        if (result.TryGetError(out var error)) {
            return error;
        }

        return await mapFunc(result.Value);
    }
}
