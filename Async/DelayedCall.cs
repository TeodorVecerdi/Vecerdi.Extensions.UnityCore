namespace Vecerdi.Extensions.UnityCore.Async;

public readonly struct DelayedCall() {
    private readonly AsyncHandler m_AsyncHandler = new();

    public void Cancel() => m_AsyncHandler.Cancel();
    public void Reschedule(TimeSpan delay, Action action) => ScheduleAsync(delay, action).Forget();

    private async UniTaskVoid ScheduleAsync(TimeSpan delay, Action action) {
        using var scope = m_AsyncHandler.Create();
        await UniTask.Delay(delay, cancellationToken: scope.Token).SuppressCancellationThrow();
        if (scope.Token.IsCancellationRequested)
            return;
        action();
    }
}
