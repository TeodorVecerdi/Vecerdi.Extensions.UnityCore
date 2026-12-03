using System.Diagnostics;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Vecerdi.Extensions.UnityCore.Logging;

namespace Vecerdi.Extensions.UnityCore.Async;

public sealed class ThrottledCall {
    private static ILogger<ThrottledCall> Logger => field ??= Loggers.For<ThrottledCall>();
    private readonly AsyncHandler m_AsyncHandler = new();
    private long m_LastInvokeTimestamp = -1;
    private bool m_IsScheduled;

    public void Cancel() {
        m_AsyncHandler.Cancel();
        m_IsScheduled = false;
    }

    public void Invoke(TimeSpan interval, Action action) {
        ArgumentNullException.ThrowIfNull(action);
        if (SynchronizationContext.Current is null) {
            throw new InvalidOperationException("ThrottledCall needs a SynchronizationContext: a delayed call would otherwise run on the thread pool.");
        }

        var now = Stopwatch.GetTimestamp();
        var last = m_LastInvokeTimestamp;
        var elapsed = Stopwatch.GetElapsedTime(last);

        if (last < 0 || elapsed >= interval) {
            // Enough time has passed, invoke immediately
            // Cancel any pending scheduled invocation
            if (m_IsScheduled) {
                m_AsyncHandler.Cancel();
                m_IsScheduled = false;
            }

            // Like a scheduled run: an action that throws is logged, and the run counts.
            try {
                action();
            } catch (Exception e) {
                Logger.LogError(e, "The action of a ThrottledCall threw");
            } finally {
                m_LastInvokeTimestamp = now;
            }
        } else if (!m_IsScheduled) {
            // Schedule invocation after remaining time
            var remainingTime = interval - elapsed;
            m_IsScheduled = true;
            ScheduleAsync(remainingTime, action);
        }
    }

    private async void ScheduleAsync(TimeSpan delay, Action action) {
        using var scope = m_AsyncHandler.Create();
        try {
            await Task.Delay(delay, cancellationToken: scope.Token).ConfigureAwait(true);
        } catch (OperationCanceledException) {
            return; // Whoever cancelled has already cleared m_IsScheduled.
        } catch (Exception e) {
            // The wait itself failed (an interval Task.Delay does not accept, for example). Nothing is scheduled any
            // more, so the next Invoke must be free to schedule again.
            m_IsScheduled = false;
            Logger.LogError(e, "A ThrottledCall could not wait for its interval");
            return;
        }

        if (scope.Token.IsCancellationRequested)
            return;

        try {
            action();
        } catch (Exception e) {
            Logger.LogError(e, "The action of a ThrottledCall threw");
        } finally {
            m_LastInvokeTimestamp = Stopwatch.GetTimestamp();
            m_IsScheduled = false;
        }
    }
}
