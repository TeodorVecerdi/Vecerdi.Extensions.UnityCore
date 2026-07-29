using System.Diagnostics;

namespace Vecerdi.Extensions.UnityCore.Async;

public readonly struct ThrottledCall() {
    private readonly AsyncHandler m_AsyncHandler = new();
    private readonly Box<long> m_LastInvokeTimestamp = new(-1);
    private readonly Box<bool> m_IsScheduled = new(false);

    public void Cancel() {
        m_AsyncHandler.Cancel();
        m_IsScheduled.Value = false;
    }

    public void Invoke(TimeSpan interval, Action action) {
        var now = Stopwatch.GetTimestamp();
        var last = m_LastInvokeTimestamp.Value;
        var elapsed = Stopwatch.GetElapsedTime(last);

        if (last < 0 || elapsed >= interval) {
            // Enough time has passed, invoke immediately
            // Cancel any pending scheduled invocation
            if (m_IsScheduled.Value) {
                m_AsyncHandler.Cancel();
                m_IsScheduled.Value = false;
            }

            action();
            m_LastInvokeTimestamp.Value = now;
        } else if (!m_IsScheduled.Value) {
            // Schedule invocation after remaining time
            var remainingTime = interval - elapsed;
            m_IsScheduled.Value = true;
            ScheduleAsync(remainingTime, action).Forget();
        }
    }

    private async UniTaskVoid ScheduleAsync(TimeSpan delay, Action action) {
        using var scope = m_AsyncHandler.Create();
        await UniTask.Delay(delay, cancellationToken: scope.Token).SuppressCancellationThrow();
        if (scope.Token.IsCancellationRequested)
            return;

        action();
        m_LastInvokeTimestamp.Value = Stopwatch.GetTimestamp();
        m_IsScheduled.Value = false;
    }
}
