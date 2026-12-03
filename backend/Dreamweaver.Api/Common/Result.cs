using System.Diagnostics.CodeAnalysis;

namespace Dreamweaver.Api.Common;

public enum ErrorKind
{
    NotFound,
    Unauthorized,
    Forbidden,
    Validation,
    Conflict,
}

/// <summary>
/// A failed use case. Services return these instead of throwing, and
/// <see cref="ResultHttpExtensions"/> turns them into status codes in one place.
/// </summary>
public sealed record Error(ErrorKind Kind, string? Detail = null, IReadOnlyDictionary<string, string[]>? FieldErrors = null)
{
    public static Error NotFound(string detail) => new(ErrorKind.NotFound, detail);

    public static Error Unauthorized(string detail = "You need to be signed in to do this.") => new(ErrorKind.Unauthorized, detail);

    public static Error Forbidden(string detail = "You don't have permission to do this.") => new(ErrorKind.Forbidden, detail);

    public static Error Validation(string field, string message) =>
        new(ErrorKind.Validation, null, new Dictionary<string, string[]> { [field] = [message] });

    public static Error Conflict(string field, string message) =>
        new(ErrorKind.Conflict, message, new Dictionary<string, string[]> { [field] = [message] });
}

/// <summary>Either a value or an <see cref="Common.Error"/>.</summary>
public sealed class Result<T>
{
    private Result(T? value, Error? error)
    {
        Value = value;
        Error = error;
    }

    public T? Value { get; }

    public Error? Error { get; }

    [MemberNotNullWhen(true, nameof(Value))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Error is null;

    public static implicit operator Result<T>(T value) => new(value, null);

    public static implicit operator Result<T>(Error error) => new(default, error);
}

/// <summary>Result of an operation that has no value on success (e.g. delete).</summary>
public sealed class Result
{
    private Result(Error? error) => Error = error;

    public static Result Success { get; } = new(null);

    public Error? Error { get; }

    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Error is null;

    public static implicit operator Result(Error error) => new(error);
}
