using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Vecerdi.Extensions.UnityCore.Logging;

namespace Vecerdi.Extensions.UnityCore.Async;

public sealed class DelayedCall {
    private static ILogger<DelayedCall> Logger => field ??= Loggers.For<DelayedCall>();
    private readonly AsyncHandler m_AsyncHandler = new();

    public void Cancel() => m_AsyncHandler.Cancel();

    public void Reschedule(TimeSpan delay, Action action) {
        if (SynchronizationContext.Current is null)
            throw new InvalidOperationException("DelayedCall needs a SynchronizationContext: the delayed call would otherwise run on the thread pool.");
        ArgumentNullException.ThrowIfNull(action);
        if (delay < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(delay), delay, "The delay cannot be negative.");
        ScheduleAsync(delay, action);
    }

    private async void ScheduleAsync(TimeSpan delay, Action action) {
        try {
            using var scope = m_AsyncHandler.Create();
            try {
                await Task.Delay(delay, cancellationToken: scope.Token).ConfigureAwait(true);
            } catch (OperationCanceledException) {
                return; // ignored
            }

            if (scope.Token.IsCancellationRequested)
                return;
            action();
        } catch (Exception e) {
            Logger.LogError(e, "The action of a DelayedCall threw");
        }
    }
}
