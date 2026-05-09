using System;
using NUnit.Framework;
using Vecerdi.Extensions.UnityCore.Errors;

namespace Vecerdi.Extensions.UnityCore.Tests.Errors;

[TestFixture]
public class ErrorTests {
    [Test]
    public void Constructor_WithValidParameters_SetsPropertiesCorrectly() {
        // Arrange
        var description = "Test error";
        var level = ErrorLevel.Error;
        var code = 42;
        var timestamp = DateTimeOffset.UtcNow;
        Exception exception = new InvalidOperationException("Test exception");

        // Act
        Error error = new(description, level, code, timestamp, exception);

        // Assert
        Assert.AreEqual(description, error.Description);
        Assert.AreEqual(level, error.Level);
        Assert.AreEqual(code, error.Code);
        Assert.AreEqual(timestamp, error.Timestamp);
        Assert.AreEqual(exception, error.Exception);
    }

    [Test]
    public void Constructor_WithoutException_SetsExceptionToNull() {
        // Arrange
        var description = "Test error";
        var level = ErrorLevel.Error;
        var code = 42;
        var timestamp = DateTimeOffset.UtcNow;

        // Act
        Error error = new(description, level, code, timestamp);

        // Assert
        Assert.IsNull(error.Exception);
    }

    [Test]
    public void PrintMembers_WhenCalled_FormatsCorrectly() {
        // Arrange
        var description = "Test error";
        var level = ErrorLevel.Error;
        var code = 42;
        DateTimeOffset timestamp = new(2023, 1, 1, 12, 0, 0, TimeSpan.Zero);
        Error error = new(description, level, code, timestamp);

        // Act
        var result = error.ToString();

        // Assert
        StringAssert.Contains("Description = Test error", result);
        StringAssert.Contains("Level = Error", result);
        StringAssert.Contains("Code = 42", result);
        StringAssert.Contains("Timestamp = 2023-01-01 12:00:00.000", result);
    }

    // Factory method tests
    [Test]
    public void Cancelled_WithDescription_ReturnsErrorWithCancelledCode() {
        // Arrange
        var description = "Operation cancelled";

        // Act
        var error = Error.Cancelled(description);

        // Assert
        Assert.AreEqual(description, error.Description);
        Assert.AreEqual(ErrorLevel.Error, error.Level);
        Assert.AreEqual(CommonErrorCodes.Cancelled, error.Code);
        Assert.IsNull(error.Exception);
    }

    [Test]
    public void Cancelled_WithCustomLevelAndException_ReturnsErrorWithSpecifiedValues() {
        // Arrange
        var description = "Operation cancelled";
        var level = ErrorLevel.Warning;
        Exception exception = new OperationCanceledException();

        // Act
        var error = Error.Cancelled(description, level, exception);

        // Assert
        Assert.AreEqual(description, error.Description);
        Assert.AreEqual(level, error.Level);
        Assert.AreEqual(CommonErrorCodes.Cancelled, error.Code);
        Assert.AreEqual(exception, error.Exception);
    }

    [Test]
    public void CancelledGeneric_WithDescription_ReturnsErrorOrWithCancelledError() {
        // Arrange
        var description = "Operation cancelled";

        // Act
        var result = Error.Cancelled<int>(description);

        // Assert
        Assert.IsTrue(result.IsError);
        Assert.AreEqual(description, result.Error?.Description);
        Assert.AreEqual(ErrorLevel.Error, result.Error?.Level);
        Assert.AreEqual(CommonErrorCodes.Cancelled, result.Error?.Code);
    }

    [Test]
    public void Unexpected_WithDescription_ReturnsErrorWithUnexpectedCode() {
        // Arrange
        var description = "Unexpected error";

        // Act
        var error = Error.Unexpected(description);

        // Assert
        Assert.AreEqual(description, error.Description);
        Assert.AreEqual(ErrorLevel.Unexpected, error.Level);
        Assert.AreEqual(CommonErrorCodes.Unexpected, error.Code);
        Assert.IsNull(error.Exception);
    }

    [Test]
    public void UnexpectedGeneric_WithDescription_ReturnsErrorOrWithUnexpectedError() {
        // Arrange
        var description = "Unexpected error";

        // Act
        var result = Error.Unexpected<string>(description);

        // Assert
        Assert.IsTrue(result.IsError);
        Assert.AreEqual(description, result.Error?.Description);
        Assert.AreEqual(ErrorLevel.Unexpected, result.Error?.Level);
        Assert.AreEqual(CommonErrorCodes.Unexpected, result.Error?.Code);
    }

    [Test]
    public void Timeout_WithDescription_ReturnsErrorWithTimeoutCode() {
        // Arrange
        var description = "Operation timed out";

        // Act
        var error = Error.Timeout(description);

        // Assert
        Assert.AreEqual(description, error.Description);
        Assert.AreEqual(ErrorLevel.Error, error.Level);
        Assert.AreEqual(CommonErrorCodes.Timeout, error.Code);
    }

    [Test]
    public void TimeoutGeneric_WithDescription_ReturnsErrorOrWithTimeoutError() {
        // Arrange
        var description = "Operation timed out";

        // Act
        var result = Error.Timeout<bool>(description);

        // Assert
        Assert.IsTrue(result.IsError);
        Assert.AreEqual(description, result.Error?.Description);
        Assert.AreEqual(ErrorLevel.Error, result.Error?.Level);
        Assert.AreEqual(CommonErrorCodes.Timeout, result.Error?.Code);
    }

    [Test]
    public void InvalidArgument_WithDescription_ReturnsErrorWithInvalidArgumentCode() {
        // Arrange
        var description = "Invalid argument";

        // Act
        var error = Error.InvalidArgument(description);

        // Assert
        Assert.AreEqual(description, error.Description);
        Assert.AreEqual(ErrorLevel.Error, error.Level);
        Assert.AreEqual(CommonErrorCodes.InvalidArgument, error.Code);
    }

    [Test]
    public void InvalidArgumentGeneric_WithDescription_ReturnsErrorOrWithInvalidArgumentError() {
        // Arrange
        var description = "Invalid argument";

        // Act
        var result = Error.InvalidArgument<double>(description);

        // Assert
        Assert.IsTrue(result.IsError);
        Assert.AreEqual(description, result.Error?.Description);
        Assert.AreEqual(ErrorLevel.Error, result.Error?.Level);
        Assert.AreEqual(CommonErrorCodes.InvalidArgument, result.Error?.Code);
    }

    [Test]
    public void InvalidOperation_WithDescription_ReturnsErrorWithInvalidOperationCode() {
        // Arrange
        var description = "Invalid operation";

        // Act
        var error = Error.InvalidOperation(description);

        // Assert
        Assert.AreEqual(description, error.Description);
        Assert.AreEqual(ErrorLevel.Error, error.Level);
        Assert.AreEqual(CommonErrorCodes.InvalidOperation, error.Code);
    }

    [Test]
    public void InvalidOperationGeneric_WithDescription_ReturnsErrorOrWithInvalidOperationError() {
        // Arrange
        var description = "Invalid operation";

        // Act
        var result = Error.InvalidOperation<float>(description);

        // Assert
        Assert.IsTrue(result.IsError);
        Assert.AreEqual(description, result.Error?.Description);
        Assert.AreEqual(ErrorLevel.Error, result.Error?.Level);
        Assert.AreEqual(CommonErrorCodes.InvalidOperation, result.Error?.Code);
    }

    [Test]
    public void Failure_WithDescription_ReturnsErrorWithFailureCode() {
        // Arrange
        var description = "Operation failed";

        // Act
        var error = Error.Failure(description);

        // Assert
        Assert.AreEqual(description, error.Description);
        Assert.AreEqual(ErrorLevel.Error, error.Level);
        Assert.AreEqual(CommonErrorCodes.Failure, error.Code);
    }

    [Test]
    public void FailureGeneric_WithDescription_ReturnsErrorOrWithFailureError() {
        // Arrange
        var description = "Operation failed";

        // Act
        var result = Error.Failure<object>(description);

        // Assert
        Assert.IsTrue(result.IsError);
        Assert.AreEqual(description, result.Error?.Description);
        Assert.AreEqual(ErrorLevel.Error, result.Error?.Level);
        Assert.AreEqual(CommonErrorCodes.Failure, result.Error?.Code);
    }

    [Test]
    public void NotFound_WithDescription_ReturnsErrorWithNotFoundCode() {
        // Arrange
        var description = "Resource not found";

        // Act
        var error = Error.NotFound(description);

        // Assert
        Assert.AreEqual(description, error.Description);
        Assert.AreEqual(ErrorLevel.Error, error.Level);
        Assert.AreEqual(CommonErrorCodes.NotFound, error.Code);
    }

    [Test]
    public void NotFoundGeneric_WithDescription_ReturnsErrorOrWithNotFoundError() {
        // Arrange
        var description = "Resource not found";

        // Act
        var result = Error.NotFound<Uri>(description);

        // Assert
        Assert.IsTrue(result.IsError);
        Assert.AreEqual(description, result.Error?.Description);
        Assert.AreEqual(ErrorLevel.Error, result.Error?.Level);
        Assert.AreEqual(CommonErrorCodes.NotFound, result.Error?.Code);
    }
}
