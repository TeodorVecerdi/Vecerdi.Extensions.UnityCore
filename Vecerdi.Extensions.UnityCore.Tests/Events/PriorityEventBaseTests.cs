using System;
using System.Collections.Generic;
using System.Threading;
using NUnit.Framework;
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
        m_Event.InvokeEvent();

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
        m_Event.InvokeEvent();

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
        m_Event.InvokeEvent();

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
        m_Event.InvokeEvent();

        // Assert
        CollectionAssert.AreEqual(new[] { 1 }, executionOrder);
        Assert.AreEqual(2, m_Event.HandlerCount);

        // Now invoke again
        executionOrder.Clear();
        m_Event.InvokeEvent();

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
        m_Event.InvokeEvent();

        // Assert - All handlers should still run, even though handler2 was "unsubscribed" during invocation
        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, executionOrder);
        Assert.AreEqual(2, m_Event.HandlerCount); // handler2 was removed after invocation

        // Now invoke again
        executionOrder.Clear();
        m_Event.InvokeEvent();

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
        m_Event.InvokeEvent();

        // Assert - All handlers should still run in this invocation
        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, executionOrder);
        Assert.AreEqual(0, m_Event.HandlerCount); // All handlers removed after invocation
    }

    [Test]
    public void Invoke_WithManyHandlersAcrossPriorities_KeepsSubscriptionOrderWithinEachPriority() {
        // Arrange - enough handlers that an unstable sort would reorder the ones sharing a priority
        const int handlerCount = 120;
        const int priorityCount = 3;
        List<int> executionOrder = new();

        for (var i = 0; i < handlerCount; i++) {
            var index = i;
            m_Event.Subscribe(() => executionOrder.Add(index), index % priorityCount);
        }

        // Act
        m_Event.InvokeEvent();

        // Assert - by priority, and by subscription order within a priority
        List<int> expected = new();
        for (var priority = 0; priority < priorityCount; priority++) {
            for (var i = priority; i < handlerCount; i += priorityCount) {
                expected.Add(i);
            }
        }

        CollectionAssert.AreEqual(expected, executionOrder);
    }

    [Test]
    public void Subscribe_TwiceWithSameHandler_InvokesItTwice() {
        // Arrange
        var callCount = 0;
        Action handler = () => callCount++;

        // Act
        m_Event.Subscribe(handler);
        m_Event.Subscribe(handler);
        m_Event.InvokeEvent();

        // Assert
        Assert.AreEqual(2, callCount);
    }

    [Test]
    public void Unsubscribe_WithHandlerSubscribedTwice_RemovesBothSubscriptions() {
        // Arrange
        var handler = () => { };
        m_Event.Subscribe(handler, 10);
        m_Event.Subscribe(handler, 20);

        // Act
        m_Event.Unsubscribe(handler);

        // Assert
        Assert.AreEqual(0, m_Event.HandlerCount);
    }

    [Test]
    public void Subscribe_DuringInvocationWithPriority_PlacesHandlerByPriority() {
        // Arrange
        List<int> executionOrder = new();
        var subscribed = false;
        var handler1 = () => executionOrder.Add(1);

        var handler2 = () => {
            executionOrder.Add(2);
            if (subscribed) return;
            subscribed = true;
            m_Event.Subscribe(handler1, -1);
        };

        m_Event.Subscribe(handler2);

        // Act
        m_Event.InvokeEvent();
        executionOrder.Clear();
        m_Event.InvokeEvent();

        // Assert - handler1 was subscribed later, but its priority puts it first
        CollectionAssert.AreEqual(new[] { 1, 2 }, executionOrder);
    }

    [Test]
    public void SubscribeThenUnsubscribe_DuringInvocation_LeavesHandlerUnsubscribed() {
        // Arrange
        List<int> executionOrder = new();
        var handler2 = () => executionOrder.Add(2);

        var handler1 = () => {
            executionOrder.Add(1);
            m_Event.Subscribe(handler2);
            m_Event.Unsubscribe(handler2);
        };

        m_Event.Subscribe(handler1);

        // Act
        m_Event.InvokeEvent();
        m_Event.InvokeEvent();

        // Assert - the queued changes are applied in the order they were made
        CollectionAssert.AreEqual(new[] { 1, 1 }, executionOrder);
        Assert.AreEqual(1, m_Event.HandlerCount);
    }

    [Test]
    public void UnsubscribeThenSubscribe_DuringInvocation_LeavesHandlerSubscribedOnce() {
        // Arrange
        List<int> executionOrder = new();
        var resubscribed = false;
        var handler2 = () => executionOrder.Add(2);

        var handler1 = () => {
            executionOrder.Add(1);
            if (resubscribed) return;
            resubscribed = true;
            m_Event.Unsubscribe(handler2);
            m_Event.Subscribe(handler2);
        };

        m_Event.Subscribe(handler1);
        m_Event.Subscribe(handler2);

        // Act
        m_Event.InvokeEvent();
        executionOrder.Clear();
        m_Event.InvokeEvent();

        // Assert
        CollectionAssert.AreEqual(new[] { 1, 2 }, executionOrder);
        Assert.AreEqual(2, m_Event.HandlerCount);
    }

    [Test]
    public void Invoke_FromInsideAHandler_AppliesQueuedChangesOnlyAfterTheOutermostInvocation() {
        // Arrange
        List<string> log = new();
        var nested = false;
        var last = () => log.Add("last");
        var added = () => log.Add("added");

        var first = () => {
            log.Add("first");
            if (nested) return;
            nested = true;

            m_Event.Unsubscribe(last);
            m_Event.Subscribe(added);
            m_Event.InvokeEvent();
        };

        m_Event.Subscribe(first);
        m_Event.Subscribe(last);

        // Act
        m_Event.InvokeEvent();

        // Assert - the nested invocation and the rest of the outer one both still see the original handlers
        CollectionAssert.AreEqual(new[] { "first", "first", "last", "last" }, log);
        Assert.AreEqual(2, m_Event.HandlerCount);

        // The queued changes were applied once the outer invocation returned
        log.Clear();
        m_Event.InvokeEvent();
        CollectionAssert.AreEqual(new[] { "first", "added" }, log);
    }

    [Test]
    public void Invoke_WithThrowingHandler_StillAppliesQueuedChanges() {
        // Arrange
        var added = () => { };
        Action throwing = null!;
        throwing = () => {
            m_Event.Subscribe(added);
            m_Event.Unsubscribe(throwing);
            throw new InvalidOperationException("Test exception");
        };

        m_Event.Subscribe(throwing);

        // Act
        Assert.Throws<InvalidOperationException>(() => m_Event.InvokeEvent());

        // Assert - the changes queued before the exception were applied
        Assert.AreEqual(1, m_Event.HandlerCount);
        Assert.DoesNotThrow(() => m_Event.InvokeEvent());

        // And the event no longer considers itself invoking: a change takes effect at once
        m_Event.Subscribe(() => { });
        Assert.AreEqual(2, m_Event.HandlerCount);
    }

    [Test]
    public void Subscribe_FromAnotherThreadDuringInvocation_DelaysRegistrationUntilInvocationIsComplete() {
        // Arrange
        var timeout = TimeSpan.FromSeconds(5);
        using var handlerEntered = new ManualResetEventSlim();
        using var releaseHandler = new ManualResetEventSlim();

        m_Event.Subscribe(() => {
            handlerEntered.Set();
            releaseHandler.Wait(timeout);
        });

        var invokingThread = new Thread(() => m_Event.InvokeEvent());
        invokingThread.Start();

        try {
            Assert.IsTrue(handlerEntered.Wait(timeout), "The handler never started.");

            // Act - must neither block on the running invocation nor change the list under it
            m_Event.Subscribe(() => { });

            // Assert
            Assert.AreEqual(1, m_Event.HandlerCount);
        } finally {
            releaseHandler.Set();
            Assert.IsTrue(invokingThread.Join(timeout), "The invocation never finished.");
        }

        Assert.AreEqual(2, m_Event.HandlerCount);
    }

    private class TestPriorityEvent : PriorityEvent {
        public int HandlerCount => Handlers.Count;
    }
}
