namespace Vecerdi.Extensions.UnityCore.Extensions;

public static class AsyncExtensions {
    public static UniTask<T> AsNonNull<T>(this UniTask<T?> task) where T : notnull => task!;

    public static async UniTask<T> ThrowIfNull<T>(this UniTask<T?> task, string? message = null) where T : notnull {
        var result = await task;
        if (result is null) {
            var defaultMessage = $"Expected a non-null result of type '{typeof(T).Name}', but the awaited task returned null.";
            throw new InvalidOperationException(message ?? defaultMessage);
        }

        return result;
    }
}
