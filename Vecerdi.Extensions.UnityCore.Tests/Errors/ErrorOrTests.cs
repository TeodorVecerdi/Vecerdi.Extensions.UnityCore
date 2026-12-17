using System;
using NUnit.Framework;
using Vecerdi.Extensions.UnityCore.Errors;

namespace Vecerdi.Extensions.UnityCore.Tests.Errors;

[TestFixture]
public class ErrorOrTests {
    // Test values and errors
    private readonly int m_TestValue = 42;
    private readonly Error m_TestError = Error.Failure("Test error");

    [Test]
    public void Constructor_WithValue_SetsValueAndClearsError() {
        // Arrange & Act
        ErrorOr<int> result = new(m_TestValue);

        // Assert
        Assert.AreEqual(m_TestValue, result.Value);
        Assert.IsNull(result.Error);
        Assert.IsFalse(result.IsError);
        Assert.IsTrue(result.HasValue);
    }

    [Test]
    public void Constructor_WithError_SetsErrorAndClearsValue() {
        // Arrange & Act
        ErrorOr<int> result = new(m_TestError);

        // Assert
        Assert.AreEqual(m_TestError, result.Error);
        Assert.IsTrue(result.IsError);
        Assert.IsFalse(result.HasValue);
    }

    [Test]
    public void Value_WhenHasValue_ReturnsValue() {
        // Arrange
        ErrorOr<int> result = new(m_TestValue);

        // Act & Assert
        Assert.AreEqual(m_TestValue, result.Value);
    }

    [Test]
    public void Constructor_WithNullError_ThrowsArgumentNullException() {
        Assert.Throws<ArgumentNullException>(() => _ = new ErrorOr<int>((Error)null!));
        Assert.Throws<ArgumentNullException>(() => {
            ErrorOr<int> converted = (Error)null!;
            _ = converted;
        });
    }

    [Test]
    public void Value_WhenHasError_ThrowsInvalidOperationException() {
        // Arrange
        ErrorOr<int> result = new(m_TestError);

        // Act & Assert
        Assert.Throws<InvalidOperationException>(() => _ = result.Value);
    }

    [Test]
    public void Error_WhenHasError_ReturnsError() {
        // Arrange
        ErrorOr<int> result = new(m_TestError);

        // Act & Assert
        Assert.AreEqual(m_TestError, result.Error);
    }

    [Test]
    public void Error_WhenHasValue_ReturnsNull() {
        // Arrange
        ErrorOr<int> result = new(m_TestValue);

        // Act & Assert
        Assert.IsNull(result.Error);
    }

    [Test]
    public void IsError_WhenHasError_ReturnsTrue() {
        // Arrange
        ErrorOr<int> result = new(m_TestError);

        // Act & Assert
        Assert.IsTrue(result.IsError);
    }

    [Test]
    public void IsError_WhenHasValue_ReturnsFalse() {
        // Arrange
        ErrorOr<int> result = new(m_TestValue);

        // Act & Assert
        Assert.IsFalse(result.IsError);
    }

    [Test]
    public void HasValue_WhenHasValue_ReturnsTrue() {
        // Arrange
        ErrorOr<int> result = new(m_TestValue);

        // Act & Assert
        Assert.IsTrue(result.HasValue);
    }

    [Test]
    public void HasValue_WhenHasError_ReturnsFalse() {
        // Arrange
        ErrorOr<int> result = new(m_TestError);

        // Act & Assert
        Assert.IsFalse(result.HasValue);
    }

    [Test]
    public void TryGetValue_WhenHasValue_ReturnsTrueAndOutputsValue() {
        // Arrange
        ErrorOr<int> result = new(m_TestValue);

        // Act
        var success = result.TryGetValue(out var value);

        // Assert
        Assert.IsTrue(success);
        Assert.AreEqual(m_TestValue, value);
    }

    [Test]
    public void TryGetValue_WhenHasError_ReturnsFalseAndOutputsDefault() {
        // Arrange
        ErrorOr<int> result = new(m_TestError);

        // Act
        var success = result.TryGetValue(out var value);

        // Assert
        Assert.IsFalse(success);
        Assert.AreEqual(0, value);
    }

    [Test]
    public void TryGetValue_WithReferenceType_WhenHasValue_ReturnsTrueAndOutputsValue() {
        // Arrange
        var testString = "test string";
        ErrorOr<string> result = new(testString);

        // Act
        var success = result.TryGetValue(out var value);

        // Assert
        Assert.IsTrue(success);
        Assert.AreEqual(testString, value);
    }

    [Test]
    public void TryGetValue_WithReferenceType_WhenHasError_ReturnsFalseAndOutputsNull() {
        // Arrange
        ErrorOr<string> result = new(m_TestError);

        // Act
        var success = result.TryGetValue(out var value);

        // Assert
        Assert.IsFalse(success);
        Assert.IsNull(value);
    }

    [Test]
    public void TryGetError_WhenHasError_ReturnsTrueAndOutputsError() {
        // Arrange
        ErrorOr<int> result = new(m_TestError);

        // Act
        var success = result.TryGetError(out var error);

        // Assert
        Assert.IsTrue(success);
        Assert.AreEqual(m_TestError, error);
    }

    [Test]
    public void TryGetError_WhenHasValue_ReturnsFalseAndOutputsNull() {
        // Arrange
        ErrorOr<int> result = new(m_TestValue);

        // Act
        var success = result.TryGetError(out var error);

        // Assert
        Assert.IsFalse(success);
        Assert.IsNull(error);
    }

    [Test]
    public void ToNullable_WhenHasValue_ReturnsErrorOrWithSameValue() {
        // Arrange
        ErrorOr<int> result = new(m_TestValue);

        // Act
        var nullableResult = result.ToNullable();

        // Assert
        Assert.IsFalse(nullableResult.IsError);
        Assert.IsTrue(nullableResult.HasValue);
        Assert.AreEqual(m_TestValue, nullableResult.Value);
    }

    [Test]
    public void ToNullable_WhenHasError_ReturnsErrorOrWithSameError() {
        // Arrange
        ErrorOr<int> result = new(m_TestError);

        // Act
        var nullableResult = result.ToNullable();

        // Assert
        Assert.IsTrue(nullableResult.IsError);
        Assert.IsFalse(nullableResult.HasValue);
        Assert.AreEqual(m_TestError, nullableResult.Error);
    }

    [Test]
    public void ToNullable_WithReferenceType_WhenHasValue_PreservesValue() {
        // Arrange
        var testString = "test string";
        ErrorOr<string> result = new(testString);

        // Act
        var nullableResult = result.ToNullable();

        // Assert
        Assert.IsFalse(nullableResult.IsError);
        Assert.IsTrue(nullableResult.HasValue);
        Assert.AreEqual(testString, nullableResult.Value);
    }

    [Test]
    public void ToNullable_WithAlreadyNullableType_PreservesType() {
        // Arrange
        int? nullableInt = 42;
        ErrorOr<int?> result = new(nullableInt);

        // Act
        var nullableResult = result.ToNullable();

        // Assert
        Assert.IsFalse(nullableResult.IsError);
        Assert.IsTrue(nullableResult.HasValue);
        Assert.AreEqual(nullableInt, nullableResult.Value);
    }

    [Test]
    public void ImplicitConversion_FromValue_CreatesSuccessResult() {
        // Arrange
        var value = 42;

        // Act
        ErrorOr<int> result = value;

        // Assert
        Assert.IsFalse(result.IsError);
        Assert.IsTrue(result.HasValue);
        Assert.AreEqual(value, result.Value);
    }

    [Test]
    public void ImplicitConversion_FromError_CreatesErrorResult() {
        // Arrange
        var error = Error.Failure("Conversion test error");

        // Act
        ErrorOr<int> result = error;

        // Assert
        Assert.IsTrue(result.IsError);
        Assert.IsFalse(result.HasValue);
        Assert.AreEqual(error, result.Error);
    }

    [Test]
    public void ImplicitConversion_FromReferenceTypeValue_CreatesSuccessResult() {
        // Arrange
        var value = "test string";

        // Act
        ErrorOr<string> result = value;

        // Assert
        Assert.IsFalse(result.IsError);
        Assert.IsTrue(result.HasValue);
        Assert.AreEqual(value, result.Value);
    }

    [Test]
    public void ImplicitConversion_FromNullReferenceValue_CreatesSuccessResultWithNull() {
        // Arrange
        string? value = null;

        // Act
        ErrorOr<string?> result = value;

        // Assert
        Assert.IsFalse(result.IsError);
        Assert.IsTrue(result.HasValue);
        Assert.IsNull(result.Value);
    }
}
