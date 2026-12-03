// The BCL has this since .NET 6.
#if !NET6_0_OR_GREATER
// ReSharper disable once CheckNamespace

namespace System.Threading.Tasks;

/// <summary>
/// Provides <see cref="Task"/> polyfills that mirror the modern .NET API surface.
/// </summary>
public static class TaskPolyfills {
    extension(Task task) {
        /// <summary>
        /// Gets a <see cref="Task"/> that completes when this task completes or when the specified
        /// <paramref name="cancellationToken"/> has cancellation requested, whichever comes first.
        /// </summary>
        /// <remarks>
        /// Unlike the runtime implementation, a cancelled waiter cannot detach its continuation from the source task;
        /// it is released when the source completes. Fine for sources that complete in bounded time.
        /// </remarks>
        public Task WaitAsync(CancellationToken cancellationToken) {
            if (task.IsCompleted || !cancellationToken.CanBeCanceled) {
                return task;
            }

            if (cancellationToken.IsCancellationRequested) {
                return Task.FromCanceled(cancellationToken);
            }

            return WaitCoreAsync(task, cancellationToken);
        }
    }

    extension<TResult>(Task<TResult> task) {
        /// <inheritdoc cref="WaitAsync(Task, CancellationToken)"/>
        public Task<TResult> WaitAsync(CancellationToken cancellationToken) {
            if (task.IsCompleted || !cancellationToken.CanBeCanceled) {
                return task;
            }

            if (cancellationToken.IsCancellationRequested) {
                return Task.FromCanceled<TResult>(cancellationToken);
            }

            return WaitCoreAsync(task, cancellationToken);
        }
    }

    private static async Task WaitCoreAsync(Task task, CancellationToken cancellationToken) {
        var cancellation = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        using (cancellationToken.Register(static state => ((TaskCompletionSource<bool>)state!).TrySetCanceled(), cancellation)) {
            var completed = await Task.WhenAny(task, cancellation.Task).ConfigureAwait(false);
            if (ReferenceEquals(completed, cancellation.Task)) {
                throw new OperationCanceledException(cancellationToken);
            }

            await task.ConfigureAwait(false);
        }
    }

    private static async Task<TResult> WaitCoreAsync<TResult>(Task<TResult> task, CancellationToken cancellationToken) {
        var cancellation = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        using (cancellationToken.Register(static state => ((TaskCompletionSource<bool>)state!).TrySetCanceled(), cancellation)) {
            var completed = await Task.WhenAny(task, cancellation.Task).ConfigureAwait(false);
            if (ReferenceEquals(completed, cancellation.Task)) {
                throw new OperationCanceledException(cancellationToken);
            }

            return await task.ConfigureAwait(false);
        }
    }
}
#endif
