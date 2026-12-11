namespace DistributedAuctions.API.Extensions;

using System.Diagnostics;
using DistributedAuctions.API.DTOs;
using DistributedAuctions.Application.Common;
using Microsoft.AspNetCore.Mvc;

/// <summary>
/// Extension methods for converting Result types to ActionResults.
/// All error responses use the RFC 7807 Problem Details format (ApiError).
/// </summary>
public static class ResultExtensions
{
    /// <summary>
    /// Converts a Result{T} to an IActionResult.
    /// Success returns OK with the value; Failure returns RFC 7807 Problem Details.
    /// </summary>
    public static IActionResult ToActionResult<T>(this Result<T> result, ControllerBase controller)
    {
        if (result.IsSuccess)
            return controller.Ok(result.Value);

        return ToErrorResult(result.Error!, controller);
    }

    /// <summary>
    /// Converts a Result{T} to an IActionResult with a created response.
    /// Success returns CreatedAtAction; Failure returns RFC 7807 Problem Details.
    /// </summary>
    public static IActionResult ToCreatedResult<T>(
        this Result<T> result,
        ControllerBase controller,
        string actionName,
        Func<T, object> routeValuesFactory)
    {
        if (result.IsSuccess)
            return controller.CreatedAtAction(actionName, routeValuesFactory(result.Value), result.Value);

        return ToErrorResult(result.Error!, controller);
    }

    /// <summary>
    /// Converts a Result to an IActionResult (for void operations).
    /// Success returns OK; Failure returns RFC 7807 Problem Details.
    /// </summary>
    public static IActionResult ToActionResult(this Result result, ControllerBase controller)
    {
        if (result.IsSuccess)
            return controller.Ok(new { message = "Operation completed successfully" });

        return ToErrorResult(result.Error!, controller);
    }

    /// <summary>
    /// Converts a Result to an IActionResult with a custom success response.
    /// </summary>
    public static IActionResult ToActionResult(this Result result, ControllerBase controller, object successResponse)
    {
        if (result.IsSuccess)
            return controller.Ok(successResponse);

        return ToErrorResult(result.Error!, controller);
    }

    /// <summary>
    /// Converts a Result to NoContent on success, or RFC 7807 Problem Details on failure.
    /// </summary>
    public static IActionResult ToNoContentResult(this Result result, ControllerBase controller)
    {
        if (result.IsSuccess)
            return controller.NoContent();

        return ToErrorResult(result.Error!, controller);
    }

    private static IActionResult ToErrorResult(Error error, ControllerBase controller)
    {
        // Get trace ID for correlation
        string traceId = Activity.Current?.Id ?? controller.HttpContext.TraceIdentifier;
        string instance = controller.HttpContext.Request.Path;

        // Create RFC 7807 Problem Details response
        ApiError apiError = ApiError.FromError(error, traceId, instance);

        // Set content type for Problem Details
        controller.HttpContext.Response.ContentType = "application/problem+json";

        return controller.StatusCode(apiError.Status, apiError);
    }
}

