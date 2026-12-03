using System.Globalization;
using System.Net;
using System.Runtime.CompilerServices;

namespace Vecerdi.Extensions.UnityCore.Errors;

/// <summary>
/// Something that went wrong: what, a code to branch on, when, and the exception behind it if there was one.
/// </summary>
/// <remarks>
/// An error is an occurrence, and its equality says so: <see cref="Timestamp"/> and <see cref="Exception"/> take
/// part in it, so two errors are equal only when they also record the same moment and the same exception. To ask
/// whether two errors are the same kind of failure, compare <see cref="Code"/>.
/// </remarks>
public sealed record Error(
    string Description,
    int Code,
    DateTimeOffset Timestamp,
    Exception? Exception = null
) {
    private bool PrintMembers(StringBuilder builder) {
        RuntimeHelpers.EnsureSufficientExecutionStack();
        builder.Append("Description = ");
        builder.Append(Description);
        builder.Append(", Code = ");
        builder.Append(Code);
        builder.Append(", Timestamp = ");
        builder.Append(Timestamp.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture));
        return true;
    }

    public ErrorOrVoid OrVoid() => new(this);
    public ErrorOr<T> Or<T>() => new(this);

    public static Error Cancelled(string description, Exception? exception = null)
        => new(description, CommonErrorCodes.Cancelled, DateTimeOffset.UtcNow, exception);

    public static ErrorOr<T> Cancelled<T>(string description, Exception? exception = null)
        => Cancelled(description, exception);

    public static Error HttpError(HttpStatusCode statusCode, string? description, Exception? exception = null) {
        description ??= statusCode.ToString();
        return new Error(description, (int)statusCode, DateTimeOffset.UtcNow, exception);
    }

    public static ErrorOr<T> HttpError<T>(HttpStatusCode statusCode, string? description, Exception? exception = null)
        => HttpError(statusCode, description, exception);

    public static Error Unexpected(string description, Exception? exception = null)
        => new(description, CommonErrorCodes.Unexpected, DateTimeOffset.UtcNow, exception);

    public static ErrorOr<T> Unexpected<T>(string description, Exception? exception = null)
        => Unexpected(description, exception);

    public static Error Timeout(string description, Exception? exception = null)
        => new(description, CommonErrorCodes.Timeout, DateTimeOffset.UtcNow, exception);

    public static ErrorOr<T> Timeout<T>(string description, Exception? exception = null)
        => Timeout(description, exception);

    public static Error InvalidArgument(string description, Exception? exception = null)
        => new(description, CommonErrorCodes.InvalidArgument, DateTimeOffset.UtcNow, exception);

    public static ErrorOr<T> InvalidArgument<T>(string description, Exception? exception = null)
        => InvalidArgument(description, exception);

    public static Error InvalidOperation(string description, Exception? exception = null)
        => new(description, CommonErrorCodes.InvalidOperation, DateTimeOffset.UtcNow, exception);

    public static ErrorOr<T> InvalidOperation<T>(string description, Exception? exception = null)
        => InvalidOperation(description, exception);

    public static Error Failure(string description, Exception? exception = null)
        => new(description, CommonErrorCodes.Failure, DateTimeOffset.UtcNow, exception);

    public static ErrorOr<T> Failure<T>(string description, Exception? exception = null)
        => Failure(description, exception);

    public static Error NotFound(string description, Exception? exception = null)
        => new(description, CommonErrorCodes.NotFound, DateTimeOffset.UtcNow, exception);

    public static ErrorOr<T> NotFound<T>(string description, Exception? exception = null)
        => NotFound(description, exception);

    public static Error Offline(string description, Exception? exception = null)
        => new(description, CommonErrorCodes.Offline, DateTimeOffset.UtcNow, exception);

    public static ErrorOr<T> Offline<T>(string description, Exception? exception = null)
        => Offline(description, exception);
}
