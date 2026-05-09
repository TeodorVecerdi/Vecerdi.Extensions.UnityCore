using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Vecerdi.Extensions.UnityCore.Events;

namespace Vecerdi.Extensions.UnityCore.Tests.Events;

[TestFixture(Category = "Events")]
public class PriorityEventBaseTests {
    private TestPriorityEvent m_Event = null!;

    [SetUp]
    public void SetUp() {
        m_Event = new TestPriorityEvent();
    }

    [Test]
    public void Subscribe_WithValidHandler_IncreasesHandlerCount() {
        // Arrange
        var handler = () => { };

        // Act
        m_Event.Subscribe(handler);

        // Assert
        Assert.AreEqual(1, m_Event.HandlerCount);
    }

    [Test]
    public void Unsubscribe_WithRegisteredHandler_DecreasesHandlerCount() {
        // Arrange
        var handler = () => { };
        m_Event.Subscribe(handler);

        // Act
        m_Event.Unsubscribe(handler);

        // Assert
        Assert.AreEqual(0, m_Event.HandlerCount);
    }

    [Test]
    public void Unsubscribe_WithUnregisteredHandler_DoesNothing() {
        // Arrange
        var handler1 = () => { };
        var handler2 = () => { };
        m_Event.Subscribe(handler1);

        // Act
        m_Event.Unsubscribe(handler2);

        // Assert
        Assert.AreEqual(1, m_Event.HandlerCount);
    }

    [Test]
    public void Subscribe_MultipleTimes_RegistersMultipleHandlers() {
        // Arrange
        var handler1 = () => { };
        var handler2 = () => { };
        var handler3 = () => { };

        // Act
        m_Event.Subscribe(handler1);
        m_Event.Subscribe(handler2);
        m_Event.Subscribe(handler3);

        // Assert
        Assert.AreEqual(3, m_Event.HandlerCount);
    }

    [Test]
    public void Invoke_WithHandlersAtDifferentPriorities_InvokesInPriorityOrder() {
        // Arrange
        List<int> executionOrder = new();

        var handler1 = () => executionOrder.Add(1);
        var handler2 = () => executionOrder.Add(2);
        var handler3 = () => executionOrder.Add(3);

        // Add handlers with different priorities (lower number = higher priority)
        m_Event.Subscribe(handler3, 30);
        m_Event.Subscribe(handler1, 10);
        m_Event.Subscribe(handler2, 20);

        // Act
        m_Event.TestInvoke();

        // Assert
        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, executionOrder);
    }

    [Test]
    public void Invoke_WithHandlersAtSamePriority_InvokesInSubscriptionOrder() {
        // Arrange
        List<int> executionOrder = new();

        var handler1 = () => executionOrder.Add(1);
        var handler2 = () => executionOrder.Add(2);
        var handler3 = () => executionOrder.Add(3);

        // Add handlers with the same priority
        m_Event.Subscribe(handler1);
        m_Event.Subscribe(handler2);
        m_Event.Subscribe(handler3);

        // Act
        m_Event.TestInvoke();

        // Assert
        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, executionOrder);
    }

    [Test]
    public void Invoke_WithMixedPriorities_RespectsOrderingRules() {
        // Arrange
        List<int> executionOrder = new();

        var handler1 = () => executionOrder.Add(1);
        var handler2 = () => executionOrder.Add(2);
        var handler3 = () => executionOrder.Add(3);
        var handler4 = () => executionOrder.Add(4);
        var handler5 = () => executionOrder.Add(5);

        // Add handlers with mixed priorities
        m_Event.Subscribe(handler3, 20); // Third
        m_Event.Subscribe(handler1, 10); // First
        m_Event.Subscribe(handler5, 20); // Fourth (same priority as 3, added later)
        m_Event.Subscribe(handler2, 10); // Second (same priority as 1, added later)
        m_Event.Subscribe(handler4, 30); // Last

        // Act
        m_Event.TestInvoke();

        // Assert
        CollectionAssert.AreEqual(new[] { 1, 2, 3, 5, 4 }, executionOrder);
    }

    [Test]
    public void Subscribe_DuringInvocation_DelaysRegistrationUntilInvocationIsComplete() {
        // Arrange
        List<int> executionOrder = new();
        var handler2 = () => executionOrder.Add(2);

        // Create a handler that subscribes handler2 during invocation
        var handler1 = () => {
            executionOrder.Add(1);
            m_Event.Subscribe(handler2);
        };

        m_Event.Subscribe(handler1);

        // Act
        LogAssert.Expect(LogType.Warning, "Subscribing to an event while it is being invoked");
        m_Event.TestInvoke();

        // Assert
        CollectionAssert.AreEqual(new[] { 1 }, executionOrder);
        Assert.AreEqual(2, m_Event.HandlerCount);

        // Now invoke again
        executionOrder.Clear();
        LogAssert.Expect(LogType.Warning, "Subscribing to an event while it is being invoked");
        m_Event.TestInvoke();

        // Both handlers should run now
        CollectionAssert.AreEqual(new[] { 1, 2 }, executionOrder);
    }

    [Test]
    public void Unsubscribe_DuringInvocation_DelaysRemovalUntilInvocationIsComplete() {
        // Arrange
        List<int> executionOrder = new();

        var handler2 = () => executionOrder.Add(2);

        // Create a handler that unsubscribes handler2 during invocation
        var handler1 = () => {
            executionOrder.Add(1);
            m_Event.Unsubscribe(handler2);
        };

        var handler3 = () => executionOrder.Add(3);

        m_Event.Subscribe(handler1);
        m_Event.Subscribe(handler2);
        m_Event.Subscribe(handler3);

        // Act
        m_Event.TestInvoke();

        // Assert - All handlers should still run, even though handler2 was "unsubscribed" during invocation
        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, executionOrder);
        Assert.AreEqual(2, m_Event.HandlerCount); // handler2 was removed after invocation

        // Now invoke again
        executionOrder.Clear();
        m_Event.TestInvoke();

        // handler2 should no longer be invoked
        CollectionAssert.AreEqual(new[] { 1, 3 }, executionOrder);
    }

    [Test]
    public void Unsubscribe_AllHandlersDuringInvocation_WorksCorrectly() {
        // Arrange
        List<int> executionOrder = new();

        var handler2 = () => executionOrder.Add(2);
        var handler3 = () => executionOrder.Add(3);

        Action handler1 = null!;
        handler1 = () => {
            executionOrder.Add(1);
            m_Event.Unsubscribe(handler1);
            m_Event.Unsubscribe(handler2);
            m_Event.Unsubscribe(handler3);
        };

        m_Event.Subscribe(handler1);
        m_Event.Subscribe(handler2);
        m_Event.Subscribe(handler3);

        // Act
        m_Event.TestInvoke();

        // Assert - All handlers should still run in this invocation
        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, executionOrder);
        Assert.AreEqual(0, m_Event.HandlerCount); // All handlers removed after invocation
    }

    private class TestPriorityEvent : PriorityEventBase<Action> {
        public int HandlerCount => Handlers.Count;

        public void TestInvoke() {
            if (Handlers.Count is 0) return;

            lock (Handlers) {
                try {
                    IsInvoking = true;
                    EnsureHandlersAreSorted();

                    for (var i = 0; i < Handlers.Count; i++) {
                        Handlers[i].Delegate.Invoke();
                    }
                } finally {
                    IsInvoking = false;
                    OnInvokeFinished();
                }
            }
        }
    }
}
