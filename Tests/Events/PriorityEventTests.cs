using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Vecerdi.Extensions.UnityCore.Events;

namespace Vecerdi.Extensions.UnityCore.Tests.Events;

[TestFixture(Category = "Events", TestOf = typeof(PriorityEvent))]
public class PriorityEventTests {
    private PriorityEvent m_Event = null!;
    private List<string> m_ExecutionLog = null!;

    [SetUp]
    public void SetUp() {
        m_Event = new PriorityEvent();
        m_ExecutionLog = new List<string>();
    }

    [Test]
    public void InvokeEvent_WithNoHandlers_DoesNothing() {
        // Act - Should not throw
        m_Event.InvokeEvent();

        // Assert
        Assert.Pass("Event invocation with no handlers should not throw");
    }

    [Test]
    public void InvokeEvent_WithSingleHandler_InvokesHandler() {
        // Arrange
        var handlerCalled = false;
        m_Event.Subscribe(() => handlerCalled = true);

        // Act
        m_Event.InvokeEvent();

        // Assert
        Assert.IsTrue(handlerCalled);
    }

    [Test]
    public void InvokeEvent_WithMultipleHandlers_InvokesAllHandlers() {
        // Arrange
        var callCount = 0;
        m_Event.Subscribe(() => callCount++);
        m_Event.Subscribe(() => callCount++);
        m_Event.Subscribe(() => callCount++);

        // Act
        m_Event.InvokeEvent();

        // Assert
        Assert.AreEqual(3, callCount);
    }

    [Test]
    public void InvokeEvent_WithExceptionInHandler_DoesNotAffectPriorHandlers() {
        // Arrange
        m_Event.Subscribe(() => m_ExecutionLog.Add("First"));
        m_Event.Subscribe(() => throw new InvalidOperationException("Test exception"));
        m_Event.Subscribe(() => m_ExecutionLog.Add("Third"));

        // Act
        Assert.Throws<InvalidOperationException>(() => m_Event.InvokeEvent(), "Test exception");

        // Assert - The first handler should have run, but the third handler should not
        // (since the exception interrupts the event call chain)
        CollectionAssert.AreEqual(new[] { "First" }, m_ExecutionLog);
    }

    [Test]
    public void InvokeEvent_WithHandlersAtDifferentPriorities_InvokesInPriorityOrder() {
        // Arrange
        m_Event.Subscribe(() => m_ExecutionLog.Add("Low Priority"), 30);
        m_Event.Subscribe(() => m_ExecutionLog.Add("Medium Priority"), 20);
        m_Event.Subscribe(() => m_ExecutionLog.Add("High Priority"), 10);

        // Act
        m_Event.InvokeEvent();

        // Assert
        CollectionAssert.AreEqual(
            new[] { "High Priority", "Medium Priority", "Low Priority" },
            m_ExecutionLog
        );
    }

    [Test]
    public void InvokeEvent_WithHandlersUnsubscribingOtherHandlers_HandlesCorrectly() {
        // Arrange
        var thirdHandler = () => m_ExecutionLog.Add("Third");

        m_Event.Subscribe(() => {
            m_ExecutionLog.Add("First");
            m_Event.Unsubscribe(thirdHandler);
        });

        m_Event.Subscribe(() => m_ExecutionLog.Add("Second"));
        m_Event.Subscribe(thirdHandler);

        // Act
        m_Event.InvokeEvent();

        // Assert - Third handler should still be called in current invocation
        CollectionAssert.AreEqual(new[] { "First", "Second", "Third" }, m_ExecutionLog);

        // But on the next invocation, it should be gone
        m_ExecutionLog.Clear();
        m_Event.InvokeEvent();
        CollectionAssert.AreEqual(new[] { "First", "Second" }, m_ExecutionLog);
    }

    [Test]
    public void InvokeEvent_WithHandlerAddingNewHandlers_NewHandlersNotCalledInCurrentInvocation() {
        // Arrange
        var newHandler = () => m_ExecutionLog.Add("New Handler");

        m_Event.Subscribe(() => {
            m_ExecutionLog.Add("First");
            m_Event.Subscribe(newHandler);
        });

        // Act
        LogAssert.Expect(LogType.Warning, "Subscribing to an event while it is being invoked");
        m_Event.InvokeEvent();

        // Assert - New handler should not be called in the current invocation
        CollectionAssert.AreEqual(new[] { "First" }, m_ExecutionLog);

        // But it should be called in the next invocation
        m_ExecutionLog.Clear();
        LogAssert.Expect(LogType.Warning, "Subscribing to an event while it is being invoked");
        m_Event.InvokeEvent();
        CollectionAssert.AreEqual(new[] { "First", "New Handler" }, m_ExecutionLog);
    }

    [Test]
    public void OperatorPlus_WithHandler_SubscribesHandler() {
        // Arrange
        ISubscribable subscribable = m_Event;
        var handlerCalled = false;
        Action handler = () => handlerCalled = true;

        // Act - Use += operator
        subscribable += handler;
        m_Event.InvokeEvent();

        // Assert
        Assert.IsTrue(handlerCalled);

        // Prevent redundant assignment warning
        _ = subscribable;
    }

    [Test]
    public void OperatorMinus_WithHandler_UnsubscribesHandler() {
        // Arrange
        ISubscribable subscribable = m_Event;
        var handlerCalled = false;
        Action handler = () => handlerCalled = true;

        // Act - Use += operator
        subscribable += handler;

        // Act - Use -= operator
        subscribable -= handler;
        m_Event.InvokeEvent();

        // Assert
        Assert.IsFalse(handlerCalled);

        // Prevent redundant assignment warning
        _ = subscribable;
    }
}
