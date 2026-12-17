using NUnit.Framework;
using Vecerdi.Extensions.UnityCore.Errors;

namespace Vecerdi.Extensions.UnityCore.Tests.Errors;

[TestFixture]
public class ErrorOrVoidTests {
    // Test error
    private readonly Error m_TestError = Error.Failure("Test error");

    [Test]
    public void Constructor_WithError_SetsError() {
        // Arrange & Act
        ErrorOrVoid result = new(m_TestError);

        // Assert
        Assert.AreEqual(m_TestError, result.Error);
        Assert.IsTrue(result.IsError);
    }

    [Test]
    public void Constructor_WithNullError_ClearsError() {
        // Arrange & Act
        ErrorOrVoid result = new(null);

        // Assert
        Assert.IsNull(result.Error);
        Assert.IsFalse(result.IsError);
    }

    [Test]
    public void DefaultConstructor_CreatesSuccessResult() {
        // Arrange & Act
        ErrorOrVoid result = new();

        // Assert
        Assert.IsNull(result.Error);
        Assert.IsFalse(result.IsError);
    }

    [Test]
    public void Error_WhenHasError_ReturnsError() {
        // Arrange
        ErrorOrVoid result = new(m_TestError);

        // Act & Assert
        Assert.AreEqual(m_TestError, result.Error);
    }

    [Test]
    public void Error_WhenSuccess_ReturnsNull() {
        // Arrange
        ErrorOrVoid result = new();

        // Act & Assert
        Assert.IsNull(result.Error);
    }

    [Test]
    public void IsError_WhenHasError_ReturnsTrue() {
        // Arrange
        ErrorOrVoid result = new(m_TestError);

        // Act & Assert
        Assert.IsTrue(result.IsError);
    }

    [Test]
    public void IsError_WhenSuccess_ReturnsFalse() {
        // Arrange
        ErrorOrVoid result = new();

        // Act & Assert
        Assert.IsFalse(result.IsError);
    }

    [Test]
    public void TryGetError_WhenHasError_ReturnsTrueAndOutputsError() {
        // Arrange
        ErrorOrVoid result = new(m_TestError);

        // Act
        var success = result.TryGetError(out var error);

        // Assert
        Assert.IsTrue(success);
        Assert.AreEqual(m_TestError, error);
    }

    [Test]
    public void TryGetError_WhenSuccess_ReturnsFalseAndOutputsNull() {
        // Arrange
        ErrorOrVoid result = new();

        // Act
        var success = result.TryGetError(out var error);

        // Assert
        Assert.IsFalse(success);
        Assert.IsNull(error);
    }

    [Test]
    public void Success_Static_ReturnsInstanceWithNoError() {
        // Act
        var result = ErrorOrVoid.Success;

        // Assert
        Assert.IsFalse(result.IsError);
        Assert.IsNull(result.Error);
    }

    [Test]
    public void ImplicitConversion_FromError_CreatesErrorResult() {
        // Arrange
        var error = Error.Failure("Conversion test error");

        // Act
        ErrorOrVoid result = error;

        // Assert
        Assert.IsTrue(result.IsError);
        Assert.AreEqual(error, result.Error);
    }
}
