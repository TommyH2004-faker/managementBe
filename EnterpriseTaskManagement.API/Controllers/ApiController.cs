using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers;

[ApiController]
public abstract class ApiController : ControllerBase
{
    protected IActionResult HandleResult<T>(
        Result<T> result,
        string message = "Thao tác thành công",
        IReadOnlyList<string>? warnings = null)
    {
        if (result.IsSuccess)
        {
            return Ok(new
            {
                isSuccess = true,
                statusCode = StatusCodes.Status200OK,
                message,
                traceId = HttpContext.TraceIdentifier,
                data = result.Value,
                warnings = warnings ?? Array.Empty<string>(),
                errors = Array.Empty<string>()
            });
        }

        return HandleFailure(result.Error);
    }

    protected IActionResult HandleResult(
        Result result,
        string message = "Thao tác thành công",
        IReadOnlyList<string>? warnings = null)
    {
        if (result.IsSuccess)
        {
            return Ok(new
            {
                isSuccess = true,
                statusCode = StatusCodes.Status200OK,
                message,
                traceId = HttpContext.TraceIdentifier,
                warnings = warnings ?? Array.Empty<string>(),
                errors = Array.Empty<string>()
            });
        }

        return HandleFailure(result.Error);
    }

    private IActionResult HandleFailure(Error error)
    {
        var response = new
        {
            isSuccess = false,
            statusCode = GetStatusCode(error.Type),
            traceId = HttpContext.TraceIdentifier,
            code = error.Code,
            message = error.Description,
            errors = new[]
            {
                new
                {
                    error.Code,
                    error.Description
                }
            }
        };

        return error.Type switch
        {
            ErrorType.Validation => BadRequest(response),

            ErrorType.NotFound => NotFound(response),

            ErrorType.Conflict => Conflict(response),

            ErrorType.Unauthorized => Unauthorized(response),

            ErrorType.Authentication => Unauthorized(response),

            ErrorType.Forbidden => StatusCode(
                StatusCodes.Status403Forbidden,
                response),

            _ => StatusCode(
                StatusCodes.Status500InternalServerError,
                response)
        };
    }

    private static int GetStatusCode(ErrorType errorType)
    {
        return errorType switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,

            ErrorType.NotFound => StatusCodes.Status404NotFound,

            ErrorType.Conflict => StatusCodes.Status409Conflict,

            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,

            ErrorType.Authentication => StatusCodes.Status401Unauthorized,

            ErrorType.Forbidden => StatusCodes.Status403Forbidden,

            _ => StatusCodes.Status500InternalServerError
        };
    }
}