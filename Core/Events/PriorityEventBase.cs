namespace Vecerdi.Extensions.UnityCore.Events;

public abstract class PriorityEventBase<TDelegate> where TDelegate : Delegate {
    protected readonly List<Handler> Handlers = [];
    private readonly object m_Lock = new();
    private readonly List<(TDelegate Handler, int Priority, bool Adding)> m_PendingHandlers = [];
    private int m_InvokeDepth;

    public void Subscribe(TDelegate handler, int priority = 0) {
        lock (m_Lock) {
            if (m_InvokeDepth > 0) {
                m_PendingHandlers.Add((handler, priority, true));
                return;
            }

            SubscribeInternal(handler, priority);
        }
    }

    public void Unsubscribe(TDelegate handler) {
        lock (m_Lock) {
            if (m_InvokeDepth > 0) {
                m_PendingHandlers.Add((handler, 0, false));
                return;
            }

            UnsubscribeInternal(handler);
        }
    }

    protected void EnterInvocation() {
        lock (m_Lock) {
            m_InvokeDepth++;
        }
    }

    protected void ExitInvocation() {
        lock (m_Lock) {
            if (--m_InvokeDepth == 0)
                FlushPending();
        }
    }

    private void SubscribeInternal(TDelegate handler, int priority) {
        var entry = new Handler(handler, priority);
        if (Handlers.Count == 0 || Handlers[^1].Priority <= priority) {
            Handlers.Add(entry);
            return;
        }

        var lo = 0;
        var hi = Handlers.Count;
        while (lo < hi) {
            var mid = (lo + hi) >>> 1;
            if (Handlers[mid].Priority <= priority) {
                lo = mid + 1;
            } else {
                hi = mid;
            }
        }

        Handlers.Insert(lo, entry);
    }

    private void UnsubscribeInternal(TDelegate handler) {
        for (var i = Handlers.Count - 1; i >= 0; i--) {
            if (Handlers[i].Delegate.Equals(handler)) {
                Handlers.RemoveAt(i);
            }
        }
    }

    private void FlushPending() {
        foreach (var (handler, priority, adding) in m_PendingHandlers) {
            if (adding) SubscribeInternal(handler, priority);
            else UnsubscribeInternal(handler);
        }

        m_PendingHandlers.Clear();
    }

    protected readonly struct Handler(TDelegate @delegate, int priority) {
        public readonly TDelegate Delegate = @delegate;
        public readonly int Priority = priority;
    }
}
