namespace DistributedCarAuction.API.DTOs;

using System.Text.Json.Serialization;

/// <summary>
/// Standard error response following RFC 7807 Problem Details format.
/// Provides consistent error responses across all API endpoints.
/// </summary>
public record ApiError
{
    /// <summary>
    /// A URI reference that identifies the problem type.
    /// </summary>
    [JsonPropertyName("type")]
    public string Type { get; init; } = "about:blank";

    /// <summary>
    /// A short, human-readable summary of the problem type.
    /// </summary>
    [JsonPropertyName("title")]
    public required string Title { get; init; }

    /// <summary>
    /// The HTTP status code.
    /// </summary>
    [JsonPropertyName("status")]
    public required int Status { get; init; }

    /// <summary>
    /// A human-readable explanation specific to this occurrence of the problem.
    /// </summary>
    [JsonPropertyName("detail")]
    public string? Detail { get; init; }

    /// <summary>
    /// A URI reference that identifies the specific occurrence of the problem.
    /// </summary>
    [JsonPropertyName("instance")]
    public string? Instance { get; init; }

    /// <summary>
    /// Correlation ID for tracing this error in logs.
    /// </summary>
    [JsonPropertyName("traceId")]
    public string? TraceId { get; init; }

    /// <summary>
    /// Machine-readable error code for programmatic handling.
    /// </summary>
    [JsonPropertyName("errorCode")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ErrorCode { get; init; }

    /// <summary>
    /// Timestamp when the error occurred.
    /// </summary>
    [JsonPropertyName("timestamp")]
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;

    /// <summary>
    /// Additional validation errors or field-specific errors.
    /// </summary>
    [JsonPropertyName("errors")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, string[]>? Errors { get; init; }

    /// <summary>
    /// Creates a Bad Request (400) error response.
    /// </summary>
    public static ApiError BadRequest(string detail, string? traceId = null, string? instance = null)
        => new()
        {
            Type = "https://tools.ietf.org/html/rfc7231#section-6.5.1",
            Title = "Bad Request",
            Status = 400,
            Detail = detail,
            TraceId = traceId,
            Instance = instance
        };

    /// <summary>
    /// Creates an Unauthorized (401) error response.
    /// </summary>
    public static ApiError Unauthorized(string detail, string? traceId = null, string? instance = null)
        => new()
        {
            Type = "https://tools.ietf.org/html/rfc7235#section-3.1",
            Title = "Unauthorized",
            Status = 401,
            Detail = detail,
            TraceId = traceId,
            Instance = instance
        };

    /// <summary>
    /// Creates a Forbidden (403) error response.
    /// </summary>
    public static ApiError Forbidden(string detail, string? traceId = null, string? instance = null)
        => new()
        {
            Type = "https://tools.ietf.org/html/rfc7231#section-6.5.3",
            Title = "Forbidden",
            Status = 403,
            Detail = detail,
            TraceId = traceId,
            Instance = instance
        };

    /// <summary>
    /// Creates a Not Found (404) error response.
    /// </summary>
    public static ApiError NotFound(string detail, string? traceId = null, string? instance = null)
        => new()
        {
            Type = "https://tools.ietf.org/html/rfc7231#section-6.5.4",
            Title = "Not Found",
            Status = 404,
            Detail = detail,
            TraceId = traceId,
            Instance = instance
        };

    /// <summary>
    /// Creates a Conflict (409) error response.
    /// </summary>
    public static ApiError Conflict(string detail, string? traceId = null, string? instance = null)
        => new()
        {
            Type = "https://tools.ietf.org/html/rfc7231#section-6.5.8",
            Title = "Conflict",
            Status = 409,
            Detail = detail,
            TraceId = traceId,
            Instance = instance
        };

    /// <summary>
    /// Creates an Unprocessable Entity (422) error response.
    /// </summary>
    public static ApiError UnprocessableEntity(string detail, string? traceId = null, string? instance = null, Dictionary<string, string[]>? errors = null)
        => new()
        {
            Type = "https://tools.ietf.org/html/rfc4918#section-11.2",
            Title = "Unprocessable Entity",
            Status = 422,
            Detail = detail,
            TraceId = traceId,
            Instance = instance,
            Errors = errors
        };

    /// <summary>
    /// Creates a Too Many Requests (429) error response.
    /// </summary>
    public static ApiError TooManyRequests(string detail, string? traceId = null, string? instance = null)
        => new()
        {
            Type = "https://tools.ietf.org/html/rfc6585#section-4",
            Title = "Too Many Requests",
            Status = 429,
            Detail = detail,
            TraceId = traceId,
            Instance = instance
        };

    /// <summary>
    /// Creates an Internal Server Error (500) error response.
    /// </summary>
    public static ApiError InternalServerError(string? detail = null, string? traceId = null, string? instance = null)
        => new()
        {
            Type = "https://tools.ietf.org/html/rfc7231#section-6.6.1",
            Title = "Internal Server Error",
            Status = 500,
            Detail = detail ?? "An unexpected error occurred. Please try again later.",
            TraceId = traceId,
            Instance = instance
        };

    /// <summary>
    /// Creates a Service Unavailable (503) error response.
    /// </summary>
    public static ApiError ServiceUnavailable(string? detail = null, string? traceId = null, string? instance = null)
        => new()
        {
            Type = "https://tools.ietf.org/html/rfc7231#section-6.6.4",
            Title = "Service Unavailable",
            Status = 503,
            Detail = detail ?? "The service is temporarily unavailable. Please try again later.",
            TraceId = traceId,
            Instance = instance
        };
}