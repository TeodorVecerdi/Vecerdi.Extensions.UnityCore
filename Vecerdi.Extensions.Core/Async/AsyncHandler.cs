namespace Vecerdi.Extensions.UnityCore.Async;

public sealed class AsyncHandler {
    /// <summary>Whether there is a current scope: one that was created and has been neither disposed nor cancelled through <see cref="Cancel"/>.</summary>
    public bool IsActive => m_Cts is not null;

    private CancellationTokenSource? m_Cts;

    public Scope Create() => new(this);
    public Scope Create(CancellationToken token) => new(this, token);
    public Scope Create(CancellationToken token1, CancellationToken token2) => new(this, token1, token2);

    /// <summary>
    /// Cancels the current scope, if there is one, and forgets it: the handler is no longer <see cref="IsActive"/>.
    /// For code that has the handler but not the scope.
    /// </summary>
    /// <remarks>
    /// The scope's token source is cancelled here and disposed by the scope, whose owner may still read
    /// <see cref="Scope.Token"/> to find out that it was cancelled.
    /// </remarks>
    public void Cancel() {
        var cts = m_Cts;
        m_Cts = null;
        cts?.Cancel();
    }

    public sealed class Scope : IDisposable {
        public CancellationToken Token => m_LinkedCts.Token;

        public void Cancel() => m_ScopeCts.Cancel();

        private readonly AsyncHandler m_Handler;
        private readonly CancellationTokenSource m_ScopeCts;
        private readonly CancellationTokenSource m_LinkedCts;

        internal Scope(AsyncHandler handler) {
            m_Handler = handler;
            m_LinkedCts = m_ScopeCts = new CancellationTokenSource();
            m_Handler.m_Cts?.Cancel();
            m_Handler.m_Cts = m_ScopeCts;
        }

        internal Scope(AsyncHandler handler, CancellationToken token) {
            m_Handler = handler;

            m_ScopeCts = new CancellationTokenSource();
            m_LinkedCts = CancellationTokenSource.CreateLinkedTokenSource(token, m_ScopeCts.Token);
            m_Handler.m_Cts?.Cancel();
            m_Handler.m_Cts = m_ScopeCts;
        }

        internal Scope(AsyncHandler handler, CancellationToken token1, CancellationToken token2) {
            m_Handler = handler;

            m_ScopeCts = new CancellationTokenSource();
            m_LinkedCts = CancellationTokenSource.CreateLinkedTokenSource(token1, token2, m_ScopeCts.Token);
            m_Handler.m_Cts?.Cancel();
            m_Handler.m_Cts = m_ScopeCts;
        }

        public void Dispose() {
            if (m_Handler.m_Cts == m_ScopeCts) {
                m_Handler.m_Cts = null;
            }

            if (m_LinkedCts != m_ScopeCts) {
                m_LinkedCts.Dispose();
            }

            m_ScopeCts.Dispose();
        }
    }
}
