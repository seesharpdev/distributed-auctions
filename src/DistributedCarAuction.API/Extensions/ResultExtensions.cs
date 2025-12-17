namespace DistributedCarAuction.API.Extensions;

using DistributedCarAuction.Application.Common;
using Microsoft.AspNetCore.Mvc;

/// <summary>
/// Extension methods for converting Result types to ActionResults.
/// </summary>
public static class ResultExtensions
{
    /// <summary>
    /// Converts a Result{T} to an IActionResult.
    /// Success returns OK with the value; Failure returns appropriate error response.
    /// </summary>
    public static IActionResult ToActionResult<T>(this Result<T> result, ControllerBase controller)
    {
        if (result.IsSuccess)
            return controller.Ok(result.Value);

        return ToErrorResult(result.Error!, controller);
    }

    /// <summary>
    /// Converts a Result{T} to an IActionResult with a created response.
    /// Success returns CreatedAtAction; Failure returns appropriate error response.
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
    /// Success returns OK; Failure returns appropriate error response.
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

    private static IActionResult ToErrorResult(Error error, ControllerBase controller)
    {
        int statusCode = error.StatusCode ?? 500;

        object errorResponse = new
        {
            error = error.Code,
            message = error.Message,
            details = error.Details
        };

        return statusCode switch
        {
            400 => controller.BadRequest(errorResponse),
            401 => controller.Unauthorized(errorResponse),
            404 => controller.NotFound(errorResponse),
            409 => controller.Conflict(errorResponse),
            _ => controller.StatusCode(statusCode, errorResponse)
        };
    }
}

