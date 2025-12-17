namespace DistributedCarAuction.API.Middleware;

using DistributedCarAuction.API.DTOs;
using DistributedCarAuction.Domain.Exceptions;
using System.Diagnostics;
using System.Text.Json;

/// <summary>
/// Global exception handling middleware that catches all unhandled exceptions
/// and converts them to consistent Problem Details responses (RFC 7807).
/// 
/// Features:
/// - Maps domain exceptions to appropriate HTTP status codes
/// - Includes correlation IDs (TraceId) for error tracking
/// - Hides sensitive exception details in production
/// - Logs all exceptions with appropriate severity levels
/// </summary>
public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    private readonly IHostEnvironment _environment;
    private readonly JsonSerializerOptions _jsonOptions;

    public GlobalExceptionMiddleware(
        RequestDelegate next, 
        ILogger<GlobalExceptionMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        // Get or create correlation ID
        string traceId = Activity.Current?.Id ?? context.TraceIdentifier;
        string instance = context.Request.Path;

        // Map exception to ApiError
        ApiError error = MapExceptionToError(exception, traceId, instance);

        // Log the exception with appropriate level
        LogException(exception, error, traceId);

        // Write response
        context.Response.StatusCode = error.Status;
        context.Response.ContentType = "application/problem+json";

        await context.Response.WriteAsync(JsonSerializer.Serialize(error, _jsonOptions));
    }

    private ApiError MapExceptionToError(Exception exception, string traceId, string instance)
    {
        return exception switch
        {
            // Domain exceptions - map to specific status codes
            EntityNotFoundException ex => ApiError.NotFound(
                ex.Message,
                traceId,
                instance),

            ConcurrencyException ex => ApiError.Conflict(
                GetSafeMessage(ex, "The resource was modified by another request. Please retry."),
                traceId,
                instance),

            BusinessRuleException ex => ApiError.BadRequest(
                ex.Message,
                traceId,
                instance),

            // Standard .NET exceptions
            ArgumentNullException ex => ApiError.BadRequest(
                GetSafeMessage(ex, "A required value was not provided."),
                traceId,
                instance),

            ArgumentException ex => ApiError.BadRequest(
                GetSafeMessage(ex, "Invalid argument provided."),
                traceId,
                instance),

            InvalidOperationException ex => ApiError.BadRequest(
                GetSafeMessage(ex, "The operation is not valid in the current state."),
                traceId,
                instance),

            UnauthorizedAccessException => ApiError.Unauthorized(
                "Access denied. Please authenticate.",
                traceId,
                instance),

            NotImplementedException => ApiError.InternalServerError(
                _environment.IsDevelopment() ? "Feature not implemented." : null,
                traceId,
                instance),

            OperationCanceledException => new ApiError
            {
                Type = "https://tools.ietf.org/html/rfc7231#section-6.5.7",
                Title = "Request Timeout",
                Status = 408,
                Detail = "The request was cancelled or timed out.",
                TraceId = traceId,
                Instance = instance
            },

            // Catch-all for unexpected exceptions
            _ => ApiError.InternalServerError(
                GetSafeMessage(exception, null),
                traceId,
                instance)
        };
    }

    /// <summary>
    /// Returns the exception message in development, or a safe fallback in production.
    /// This prevents leaking sensitive information in error responses.
    /// </summary>
    private string GetSafeMessage(Exception exception, string? fallbackMessage)
    {
        if (_environment.IsDevelopment())
        {
            return exception.Message;
        }

        return fallbackMessage ?? "An unexpected error occurred. Please try again later.";
    }

    private void LogException(Exception exception, ApiError error, string traceId)
    {
        // Use structured logging with correlation ID
        using (_logger.BeginScope(new Dictionary<string, object>
        {
            ["TraceId"] = traceId,
            ["ErrorCode"] = (exception as DomainException)?.ErrorCode ?? "UNKNOWN"
        }))
        {
            switch (error.Status)
            {
                case >= 500:
                    // Server errors - log as errors with full stack trace
                    _logger.LogError(exception, 
                        "Unhandled exception occurred. Status: {StatusCode}, Type: {ExceptionType}", 
                        error.Status, 
                        exception.GetType().Name);
                    break;

                case 409:
                    // Concurrency conflicts - log as warnings (expected in high-concurrency scenarios)
                    _logger.LogWarning(
                        "Concurrency conflict. Status: {StatusCode}, Message: {Message}", 
                        error.Status, 
                        exception.Message);
                    break;

                case >= 400:
                    // Client errors - log as information (not our fault)
                    _logger.LogInformation(
                        "Client error. Status: {StatusCode}, Type: {ExceptionType}, Message: {Message}", 
                        error.Status, 
                        exception.GetType().Name,
                        exception.Message);
                    break;

                default:
                    _logger.LogWarning(exception, 
                        "Unexpected status code. Status: {StatusCode}", 
                        error.Status);
                    break;
            }
        }
    }
}

/// <summary>
/// Extension methods for registering the global exception middleware.
/// </summary>
public static class GlobalExceptionMiddlewareExtensions
{
    /// <summary>
    /// Adds the global exception handling middleware to the pipeline.
    /// Should be registered early in the pipeline to catch all exceptions.
    /// </summary>
    public static IApplicationBuilder UseGlobalExceptionHandler(this IApplicationBuilder app)
    {
        return app.UseMiddleware<GlobalExceptionMiddleware>();
    }
}