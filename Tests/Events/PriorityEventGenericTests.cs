using System;
using System.Collections.Generic;
using NUnit.Framework;
using Vecerdi.Extensions.UnityCore.Events;

namespace Vecerdi.Extensions.UnityCore.Tests.Events;

[TestFixture(Category = "Events")]
public class PriorityEventGenericTests {
    private PriorityEvent<string> m_SingleParamEvent = null!;
    private List<string> m_SingleParamLog = null!;

    [SetUp]
    public void SetUp() {
        m_SingleParamEvent = new PriorityEvent<string>();
        m_SingleParamLog = new List<string>();
    }

    [Test]
    public void SingleParam_InvokeEvent_WithNoHandlers_DoesNothing() {
        // Act - Should not throw
        m_SingleParamEvent.InvokeEvent("test");

        // Assert
        Assert.Pass("Event invocation with no handlers should not throw");
    }

    [Test]
    public void SingleParam_InvokeEvent_WithMultipleHandlers_PassesCorrectParameter() {
        // Arrange
        string? capturedParam1 = null;
        string? capturedParam2 = null;

        m_SingleParamEvent.Subscribe(param => capturedParam1 = param);
        m_SingleParamEvent.Subscribe(param => capturedParam2 = param);

        // Act
        m_SingleParamEvent.InvokeEvent("test parameter");

        // Assert
        Assert.AreEqual("test parameter", capturedParam1);
        Assert.AreEqual("test parameter", capturedParam2);
    }

    [Test]
    public void SingleParam_InvokeEvent_WithHandlersAtDifferentPriorities_MaintainsOrder() {
        // Arrange
        m_SingleParamEvent.Subscribe(param => m_SingleParamLog.Add($"Priority 30: {param}"), 30);
        m_SingleParamEvent.Subscribe(param => m_SingleParamLog.Add($"Priority 10: {param}"), 10);
        m_SingleParamEvent.Subscribe(param => m_SingleParamLog.Add($"Priority 20: {param}"), 20);

        // Act
        m_SingleParamEvent.InvokeEvent("test");

        // Assert
        CollectionAssert.AreEqual(
            new[] { "Priority 10: test", "Priority 20: test", "Priority 30: test" },
            m_SingleParamLog
        );
    }

    [Test]
    public void SingleParam_InvokeEvent_WithManyInvocations_CallsEachTimeWithCorrectParameter() {
        // Arrange
        List<string> receivedValues = new();
        m_SingleParamEvent.Subscribe(param => receivedValues.Add(param));

        // Act
        m_SingleParamEvent.InvokeEvent("first");
        m_SingleParamEvent.InvokeEvent("second");
        m_SingleParamEvent.InvokeEvent("third");

        // Assert
        CollectionAssert.AreEqual(new[] { "first", "second", "third" }, receivedValues);
    }

    [Test]
    public void SingleParam_OperatorPlus_WithHandler_SubscribesHandler() {
        // Arrange
        ISubscribable<string> subscribable = m_SingleParamEvent;
        string? receivedValue = null;
        Action<string> handler = param => receivedValue = param;

        // Act - Use += operator
        subscribable += handler;
        m_SingleParamEvent.InvokeEvent("test value");

        // Assert
        Assert.AreEqual("test value", receivedValue);

        // Prevent redundant assignment warning
        _ = subscribable;
    }

    [Test]
    public void SingleParam_OperatorMinus_WithHandler_UnsubscribesHandler() {
        // Arrange
        ISubscribable<string> subscribable = m_SingleParamEvent;
        string? receivedValue = null;
        Action<string> handler = param => receivedValue = param;

        // Act - Use += operator
        subscribable += handler;

        // Act - Use -= operator
        subscribable -= handler;
        m_SingleParamEvent.InvokeEvent("test value");

        // Assert
        Assert.IsNull(receivedValue);

        // Prevent redundant assignment warning
        _ = subscribable;
    }

    private PriorityEvent<int, string> m_DualParamEvent = null!;
    private List<string> m_DualParamLog = null!;

    [SetUp]
    public void SetUpDualParamTests() {
        m_DualParamEvent = new PriorityEvent<int, string>();
        m_DualParamLog = new List<string>();
    }

    [Test]
    public void DualParam_InvokeEvent_WithNoHandlers_DoesNothing() {
        // Act - Should not throw
        m_DualParamEvent.InvokeEvent(42, "test");

        // Assert
        Assert.Pass("Dual param event invocation with no handlers should not throw");
    }

    [Test]
    public void DualParam_InvokeEvent_WithMultipleHandlers_PassesCorrectParameters() {
        // Arrange
        var capturedParam1 = 0;
        string? capturedParam2 = null;

        m_DualParamEvent.Subscribe((int1, str) => {
            capturedParam1 = int1;
            capturedParam2 = str;
        });

        // Act
        m_DualParamEvent.InvokeEvent(42, "test parameter");

        // Assert
        Assert.AreEqual(42, capturedParam1);
        Assert.AreEqual("test parameter", capturedParam2);
    }

    [Test]
    public void DualParam_InvokeEvent_WithHandlersAtDifferentPriorities_MaintainsOrder() {
        // Arrange
        m_DualParamEvent.Subscribe((i, s) => m_DualParamLog.Add($"Priority 30: {i}, {s}"), 30);
        m_DualParamEvent.Subscribe((i, s) => m_DualParamLog.Add($"Priority 10: {i}, {s}"), 10);
        m_DualParamEvent.Subscribe((i, s) => m_DualParamLog.Add($"Priority 20: {i}, {s}"), 20);

        // Act
        m_DualParamEvent.InvokeEvent(42, "test");

        // Assert
        CollectionAssert.AreEqual(
            new[] { "Priority 10: 42, test", "Priority 20: 42, test", "Priority 30: 42, test" },
            m_DualParamLog
        );
    }

    [Test]
    public void DualParam_InvokeEvent_WithManyInvocations_CallsEachTimeWithCorrectParameters() {
        // Arrange
        List<(int, string)> receivedValues = new();
        m_DualParamEvent.Subscribe((i, s) => receivedValues.Add((i, s)));

        // Act
        m_DualParamEvent.InvokeEvent(1, "first");
        m_DualParamEvent.InvokeEvent(2, "second");
        m_DualParamEvent.InvokeEvent(3, "third");

        // Assert
        Assert.AreEqual(3, receivedValues.Count);
        Assert.AreEqual((1, "first"), receivedValues[0]);
        Assert.AreEqual((2, "second"), receivedValues[1]);
        Assert.AreEqual((3, "third"), receivedValues[2]);
    }

    [Test]
    public void DualParam_OperatorPlus_WithHandler_SubscribesHandler() {
        // Arrange
        ISubscribable<int, string> subscribable = m_DualParamEvent;
        var capturedInt = 0;
        string? capturedString = null;
        Action<int, string> handler = (i, s) => {
            capturedInt = i;
            capturedString = s;
        };

        // Act - Use += operator
        subscribable += handler;
        m_DualParamEvent.InvokeEvent(42, "test value");

        // Assert
        Assert.AreEqual(42, capturedInt);
        Assert.AreEqual("test value", capturedString);

        // Prevent redundant assignment warning
        _ = subscribable;
    }

    [Test]
    public void DualParam_OperatorMinus_WithHandler_UnsubscribesHandler() {
        // Arrange
        ISubscribable<int, string> subscribable = m_DualParamEvent;
        var capturedInt = 0;
        string? capturedString = null;
        Action<int, string> handler = (i, s) => {
            capturedInt = i;
            capturedString = s;
        };

        // Act - Use += operator
        subscribable += handler;

        // Act - Use -= operator
        subscribable -= handler;
        m_DualParamEvent.InvokeEvent(42, "test value");

        // Assert
        Assert.AreEqual(0, capturedInt); // Should remain unchanged
        Assert.IsNull(capturedString); // Should remain unchanged

        // Prevent redundant assignment warning
        _ = subscribable;
    }

    [Test]
    public void DualParam_InvokeEvent_WithExceptionInHandler_PropagatesException() {
        // Arrange
        m_DualParamEvent.Subscribe((_, _) => m_DualParamLog.Add("First handler"));
        m_DualParamEvent.Subscribe((_, _) => throw new ArgumentException("Test exception"));
        m_DualParamEvent.Subscribe((_, _) => m_DualParamLog.Add("Third handler"));

        // Act & Assert
        var ex = Assert.Throws<ArgumentException>(() => m_DualParamEvent.InvokeEvent(42, "test"));
        Assert.AreEqual("Test exception", ex.Message);

        // First handler should execute, third should not
        CollectionAssert.AreEqual(new[] { "First handler" }, m_DualParamLog);
    }
}
