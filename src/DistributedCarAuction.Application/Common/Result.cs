namespace DistributedCarAuction.Application.Common;

/// <summary>
/// Represents the result of an operation that can succeed or fail.
/// Use this for operations where failure is a normal, expected outcome (not exceptional).
/// </summary>
public class Result
{
    protected Result(bool isSuccess, Error? error)
    {
        if (isSuccess && error != null)
            throw new InvalidOperationException("Success result cannot have an error.");
        if (!isSuccess && error == null)
            throw new InvalidOperationException("Failure result must have an error.");

        IsSuccess = isSuccess;
        Error = error;
    }

    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public Error? Error { get; }

    /// <summary>
    /// Creates a successful result.
    /// </summary>
    public static Result Success() => new(true, null);

    /// <summary>
    /// Creates a failed result with the specified error.
    /// </summary>
    public static Result Failure(Error error) => new(false, error);

    /// <summary>
    /// Creates a failed result with a simple error message.
    /// </summary>
    public static Result Failure(string code, string message) 
        => new(false, new Error(code, message));
}

/// <summary>
/// Represents the result of an operation that returns a value.
/// </summary>
/// <typeparam name="T">The type of the value returned on success.</typeparam>
public class Result<T> : Result
{
    private readonly T? _value;

    private Result(T value) : base(true, null)
    {
        _value = value;
    }

    private Result(Error error) : base(false, error)
    {
        _value = default;
    }

    /// <summary>
    /// Gets the value if the result is successful.
    /// Throws if accessed on a failed result.
    /// </summary>
    public T Value => IsSuccess 
        ? _value! 
        : throw new InvalidOperationException("Cannot access Value on a failed result. Check IsSuccess first.");

    /// <summary>
    /// Gets the value or a default if the result failed.
    /// </summary>
    public T? ValueOrDefault => _value;

    /// <summary>
    /// Creates a successful result with the specified value.
    /// </summary>
    public static Result<T> Success(T value) => new(value);

    /// <summary>
    /// Creates a failed result with the specified error.
    /// </summary>
    public new static Result<T> Failure(Error error) => new(error);

    /// <summary>
    /// Creates a failed result with a simple error message.
    /// </summary>
    public new static Result<T> Failure(string code, string message) 
        => new(new Error(code, message));

    /// <summary>
    /// Implicit conversion from value to successful result.
    /// </summary>
    public static implicit operator Result<T>(T value) => Success(value);

    /// <summary>
    /// Implicit conversion from error to failed result.
    /// </summary>
    public static implicit operator Result<T>(Error error) => Failure(error);
}

/// <summary>
/// Represents an error with a code and message.
/// </summary>
public record Error(string Code, string Message)
{
    /// <summary>
    /// HTTP status code hint for this error (used by controllers).
    /// </summary>
    public int? StatusCode { get; init; }

    /// <summary>
    /// Additional details about the error.
    /// </summary>
    public Dictionary<string, object>? Details { get; init; }

    // Common error factory methods
    public static Error NotFound(string entityType, Guid id) 
        => new("NOT_FOUND", $"{entityType} with ID {id} was not found.") { StatusCode = 404 };

    public static Error NotFound(string message) 
        => new("NOT_FOUND", message) { StatusCode = 404 };

    public static Error Validation(string message) 
        => new("VALIDATION_ERROR", message) { StatusCode = 400 };

    public static Error Validation(string message, Dictionary<string, object> details) 
        => new("VALIDATION_ERROR", message) { StatusCode = 400, Details = details };

    public static Error Conflict(string message) 
        => new("CONFLICT", message) { StatusCode = 409 };

    public static Error BusinessRule(string code, string message) 
        => new(code, message) { StatusCode = 400 };

    public static Error InvalidState(string message) 
        => new("INVALID_STATE", message) { StatusCode = 400 };

    public static Error Unauthorized(string message = "Access denied.") 
        => new("UNAUTHORIZED", message) { StatusCode = 401 };

    public static Error Internal(string message = "An unexpected error occurred.") 
        => new("INTERNAL_ERROR", message) { StatusCode = 500 };
}

/// <summary>
/// Extension methods for Result types.
/// </summary>
public static class ResultExtensions
{
    /// <summary>
    /// Maps the value of a successful result to a new value.
    /// </summary>
    public static Result<TOut> Map<TIn, TOut>(this Result<TIn> result, Func<TIn, TOut> mapper)
    {
        return result.IsSuccess 
            ? Result<TOut>.Success(mapper(result.Value)) 
            : Result<TOut>.Failure(result.Error!);
    }

    /// <summary>
    /// Chains a result-returning operation onto a successful result.
    /// </summary>
    public static Result<TOut> Bind<TIn, TOut>(this Result<TIn> result, Func<TIn, Result<TOut>> binder)
    {
        return result.IsSuccess 
            ? binder(result.Value) 
            : Result<TOut>.Failure(result.Error!);
    }

    /// <summary>
    /// Executes an action if the result is successful.
    /// </summary>
    public static Result<T> OnSuccess<T>(this Result<T> result, Action<T> action)
    {
        if (result.IsSuccess)
            action(result.Value);
        return result;
    }

    /// <summary>
    /// Executes an action if the result is a failure.
    /// </summary>
    public static Result<T> OnFailure<T>(this Result<T> result, Action<Error> action)
    {
        if (result.IsFailure)
            action(result.Error!);
        return result;
    }

    /// <summary>
    /// Returns the value or executes a fallback function if failed.
    /// </summary>
    public static T GetValueOrElse<T>(this Result<T> result, Func<Error, T> fallback)
    {
        return result.IsSuccess ? result.Value : fallback(result.Error!);
    }

    /// <summary>
    /// Converts a Result to a Result{T} by providing a value.
    /// </summary>
    public static Result<T> ToResult<T>(this Result result, T value)
    {
        return result.IsSuccess 
            ? Result<T>.Success(value) 
            : Result<T>.Failure(result.Error!);
    }
}