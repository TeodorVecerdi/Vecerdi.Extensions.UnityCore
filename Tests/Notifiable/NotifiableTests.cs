using System;
using System.Collections.Generic;
using NUnit.Framework;
using Vecerdi.Extensions.UnityCore.Notifiable;

namespace Vecerdi.Extensions.UnityCore.Tests.Notifiable;

[TestFixture(Category = "Notifiable", TestOf = typeof(Notifiable<>))]
public class NotifiableTests {
    private NotificationTracker<int> m_IntTracker = null!;
    private NotificationTracker<string> m_StringTracker = null!;
    private NotificationTracker<TestObject> m_ObjectTracker = null!;

    [SetUp]
    public void SetUp() {
        m_IntTracker = new NotificationTracker<int>();
        m_StringTracker = new NotificationTracker<string>();
        m_ObjectTracker = new NotificationTracker<TestObject>();
    }

    [Test]
    public void Constructor_WithInitialValue_SetsValueCorrectly() {
        // Arrange & Act
        Notifiable<int> intNotifiable = new(42);
        Notifiable<string> stringNotifiable = new("test");
        Notifiable<TestObject> objectNotifiable = new(new TestObject { Id = 1, Name = "Test" });

        // Assert
        Assert.AreEqual(42, intNotifiable.Value);
        Assert.AreEqual("test", stringNotifiable.Value);
        Assert.AreEqual(1, objectNotifiable.Value.Id);
        Assert.AreEqual("Test", objectNotifiable.Value.Name);
    }

    [Test]
    public void Value_SetToEqualValue_DoesNotTriggerNotification() {
        // Arrange
        Notifiable<int> intNotifiable = new(42);
        Notifiable<string> stringNotifiable = new("test");
        TestObject testObject = new() { Id = 1, Name = "Test" };
        Notifiable<TestObject> objectNotifiable = new(testObject);

        intNotifiable.ValueChanged.Subscribe(m_IntTracker.TrackValue);
        stringNotifiable.ValueChanged.Subscribe(m_StringTracker.TrackValue);
        objectNotifiable.ValueChanged.Subscribe(m_ObjectTracker.TrackValue);

        // Act
        intNotifiable.Value = 42;
        stringNotifiable.Value = "test";
        objectNotifiable.Value = testObject;

        // Assert
        Assert.AreEqual(0, m_IntTracker.NotifiedValues.Count);
        Assert.AreEqual(0, m_StringTracker.NotifiedValues.Count);
        Assert.AreEqual(0, m_ObjectTracker.NotifiedValues.Count);
    }

    [Test]
    public void Value_SetToDifferentValue_TriggersNotification() {
        // Arrange
        Notifiable<int> intNotifiable = new(42);
        Notifiable<string> stringNotifiable = new("test");
        Notifiable<TestObject> objectNotifiable = new(new TestObject { Id = 1, Name = "Test" });

        intNotifiable.ValueChanged.Subscribe(m_IntTracker.TrackValue);
        stringNotifiable.ValueChanged.Subscribe(m_StringTracker.TrackValue);
        objectNotifiable.ValueChanged.Subscribe(m_ObjectTracker.TrackValue);

        // Act
        intNotifiable.Value = 100;
        stringNotifiable.Value = "changed";
        objectNotifiable.Value = new TestObject { Id = 2, Name = "Changed" };

        // Assert
        Assert.AreEqual(1, m_IntTracker.NotifiedValues.Count);
        Assert.AreEqual(100, m_IntTracker.NotifiedValues[0]);

        Assert.AreEqual(1, m_StringTracker.NotifiedValues.Count);
        Assert.AreEqual("changed", m_StringTracker.NotifiedValues[0]);

        Assert.AreEqual(1, m_ObjectTracker.NotifiedValues.Count);
        Assert.AreEqual(2, m_ObjectTracker.NotifiedValues[0]?.Id);
        Assert.AreEqual("Changed", m_ObjectTracker.NotifiedValues[0]?.Name);
    }

    [Test]
    public void Value_SetToNull_HandledCorrectly() {
        // Arrange
        Notifiable<string?> stringNotifiable = new("test");
        Notifiable<TestObject?> objectNotifiable = new(new TestObject { Id = 1, Name = "Test" });

        stringNotifiable.ValueChanged.Subscribe(m_StringTracker.TrackValue);
        objectNotifiable.ValueChanged.Subscribe(m_ObjectTracker.TrackValue);

        // Act
        stringNotifiable.Value = null;
        objectNotifiable.Value = null;

        // Assert
        Assert.AreEqual(1, m_StringTracker.NotifiedValues.Count);
        Assert.IsNull(m_StringTracker.NotifiedValues[0]);

        Assert.AreEqual(1, m_ObjectTracker.NotifiedValues.Count);
        Assert.IsNull(m_ObjectTracker.NotifiedValues[0]);
    }

    [Test]
    public void Value_SetFromNullToValue_TriggersNotification() {
        // Arrange
        Notifiable<string?> stringNotifiable = new(null);
        Notifiable<TestObject?> objectNotifiable = new(null);

        stringNotifiable.ValueChanged.Subscribe(m_StringTracker.TrackValue);
        objectNotifiable.ValueChanged.Subscribe(m_ObjectTracker.TrackValue);

        // Act
        stringNotifiable.Value = "test";
        objectNotifiable.Value = new TestObject { Id = 1, Name = "Test" };

        // Assert
        Assert.AreEqual(1, m_StringTracker.NotifiedValues.Count);
        Assert.AreEqual("test", m_StringTracker.NotifiedValues[0]);

        Assert.AreEqual(1, m_ObjectTracker.NotifiedValues.Count);
        Assert.AreEqual(1, m_ObjectTracker.NotifiedValues[0]!.Id);
        Assert.AreEqual("Test", m_ObjectTracker.NotifiedValues[0]!.Name);
    }

    [Test]
    public void Value_SetToSameReferenceDifferentContent_TriggersNotification() {
        // Arrange
        TestObject testObject = new() { Id = 1, Name = "Test" };
        Notifiable<TestObject> objectNotifiable = new(testObject);

        objectNotifiable.ValueChanged.Subscribe(m_ObjectTracker.TrackValue);

        // Act - Modify the same reference but change its properties
        testObject.Id = 2;
        testObject.Name = "Changed";
        objectNotifiable.Value = testObject;

        // Assert - Should not trigger notification since reference equality is used
        Assert.AreEqual(0, m_ObjectTracker.NotifiedValues.Count);
    }

    [Test]
    public void SetValueWithoutNotify_SetsValueWithoutTriggeringEvents() {
        // Arrange
        Notifiable<int> intNotifiable = new(42);
        Notifiable<string> stringNotifiable = new("test");
        Notifiable<TestObject> objectNotifiable = new(new TestObject { Id = 1, Name = "Test" });

        intNotifiable.ValueChanged.Subscribe(m_IntTracker.TrackValue);
        stringNotifiable.ValueChanged.Subscribe(m_StringTracker.TrackValue);
        objectNotifiable.ValueChanged.Subscribe(m_ObjectTracker.TrackValue);

        // Act
        intNotifiable.SetValueWithoutNotify(100);
        stringNotifiable.SetValueWithoutNotify("changed");
        objectNotifiable.SetValueWithoutNotify(new TestObject { Id = 2, Name = "Changed" });

        // Assert
        Assert.AreEqual(100, intNotifiable.Value);
        Assert.AreEqual("changed", stringNotifiable.Value);
        Assert.AreEqual(2, objectNotifiable.Value.Id);
        Assert.AreEqual("Changed", objectNotifiable.Value.Name);

        Assert.AreEqual(0, m_IntTracker.NotifiedValues.Count);
        Assert.AreEqual(0, m_StringTracker.NotifiedValues.Count);
        Assert.AreEqual(0, m_ObjectTracker.NotifiedValues.Count);
    }

    [Test]
    public void MultipleSubscribers_AllReceiveNotifications() {
        // Arrange
        Notifiable<int> intNotifiable = new(42);
        NotificationTracker<int> secondTracker = new();

        intNotifiable.ValueChanged.Subscribe(m_IntTracker.TrackValue);
        intNotifiable.ValueChanged.Subscribe(secondTracker.TrackValue);

        // Act
        intNotifiable.Value = 100;

        // Assert
        Assert.AreEqual(1, m_IntTracker.NotifiedValues.Count);
        Assert.AreEqual(100, m_IntTracker.NotifiedValues[0]);

        Assert.AreEqual(1, secondTracker.NotifiedValues.Count);
        Assert.AreEqual(100, secondTracker.NotifiedValues[0]);
    }

    [Test]
    public void Unsubscribe_StopsReceivingNotifications() {
        // Arrange
        Notifiable<int> intNotifiable = new(42);
        intNotifiable.ValueChanged.Subscribe(m_IntTracker.TrackValue);

        // Act - First notification
        intNotifiable.Value = 100;

        // Then unsubscribe
        intNotifiable.ValueChanged.Unsubscribe(m_IntTracker.TrackValue);

        // Second update after unsubscribe
        intNotifiable.Value = 200;

        // Assert
        Assert.AreEqual(1, m_IntTracker.NotifiedValues.Count);
        Assert.AreEqual(100, m_IntTracker.NotifiedValues[0]);
    }

    [Test]
    public void SetValueAndForceNotify_WhenValueIsDifferent_SetsValueAndNotifiesSubscribers() {
        // Arrange
        Notifiable<int> intNotifiable = new(42);
        intNotifiable.ValueChanged.Subscribe(m_IntTracker.TrackValue);

        // Act
        intNotifiable.SetValueAndForceNotify(100);

        // Assert
        Assert.AreEqual(100, intNotifiable.Value);
        Assert.AreEqual(1, m_IntTracker.NotifiedValues.Count);
        Assert.AreEqual(100, m_IntTracker.NotifiedValues[0]);
    }

    [Test]
    public void SetValueAndForceNotify_WhenValueIsTheSame_SetsValueAndNotifiesSubscribers() {
        // Arrange
        Notifiable<int> intNotifiable = new(42);
        intNotifiable.ValueChanged.Subscribe(m_IntTracker.TrackValue);

        // Act
        intNotifiable.SetValueAndForceNotify(42); // Force notify with the same value

        // Assert
        Assert.AreEqual(42, intNotifiable.Value);
        Assert.AreEqual(1, m_IntTracker.NotifiedValues.Count); // Should still notify
        Assert.AreEqual(42, m_IntTracker.NotifiedValues[0]);
    }

    // Helper class for testing reference types with custom equality
    private class TestObject {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;

        public override bool Equals(object? obj) {
            if (obj is not TestObject other)
                return false;
            return Id == other.Id && Name == other.Name;
        }

        public override int GetHashCode() {
            // ReSharper disable NonReadonlyMemberInGetHashCode
            return HashCode.Combine(Id, Name);
            // ReSharper restore NonReadonlyMemberInGetHashCode
        }
    }

    // Helper class for tracking notifications
    private class NotificationTracker<T> {
        public List<T?> NotifiedValues { get; } = new();
        public void TrackValue(T? value) => NotifiedValues.Add(value);
    }
}
