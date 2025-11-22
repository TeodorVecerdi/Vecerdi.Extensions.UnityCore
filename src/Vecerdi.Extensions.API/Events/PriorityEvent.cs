
namespace Vecerdi.Extensions.UnityCore.Events;

public class PriorityEvent : PriorityEventBase<Action>, IInvokable, ISubscribable {
    public void InvokeEvent() {
        lock (Handlers) {
            try {
                IsInvoking = true;
                EnsureHandlersAreSorted();

                for (var i = 0; i < Handlers.Count; i++) {
                    Handlers[i].Delegate();
                }
            } finally {
                IsInvoking = false;
                OnInvokeFinished();
            }
        }
    }
}

public class PriorityEvent<T> : PriorityEventBase<Action<T>>, IInvokable<T>, ISubscribable<T> {
    public void InvokeEvent(T argument) {
        lock (Handlers) {
            try {
                IsInvoking = true;
                EnsureHandlersAreSorted();

                for (var i = 0; i < Handlers.Count; i++) {
                    Handlers[i].Delegate(argument);
                }
            } finally {
                IsInvoking = false;
                OnInvokeFinished();
            }
        }
    }
}

public class PriorityEvent<T1, T2> : PriorityEventBase<Action<T1, T2>>, IInvokable<T1, T2>, ISubscribable<T1, T2> {
    public void InvokeEvent(T1 arg1, T2 arg2) {
        lock (Handlers) {
            try {
                IsInvoking = true;
                EnsureHandlersAreSorted();
                for (var i = 0; i < Handlers.Count; i++) {
                    Handlers[i].Delegate(arg1, arg2);
                }
            } finally {
                IsInvoking = false;
                OnInvokeFinished();
            }
        }
    }
}
