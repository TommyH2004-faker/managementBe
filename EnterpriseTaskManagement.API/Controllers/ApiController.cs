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
        var field = GetFieldForError(error);

        var response = new
        {
            isSuccess = false,
            statusCode = GetStatusCode(error.Type),
            traceId = HttpContext.TraceIdentifier,
            code = error.Code,
            message = error.Description,
            field,
            errors = new[]
            {
                new
                {
                    error.Code,
                    error.Description,
                    field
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

    /// <summary>
    /// Ánh xạ mã lỗi domain từ handler về tên trường form để frontend tô đỏ đúng ô nhập liệu
    /// khi tạo nhân viên (ví dụ: "Email.InvalidGmail" -> "Email").
    /// </summary>
    private static string? GetFieldForError(Error error)
    {
        return error.Code switch
        {
            "Employee.Code.Required" => "EmployeeCode",
            "Employee.Code.AlreadyExists" => "EmployeeCode",
            "Email.Empty" => "Email",
            "Email.Invalid" => "Email",
            "Email.InvalidGmail" => "Email",
            "Employee.Email.AlreadyExists" => "Email",
            "Employee.Account.Locked" => "Email",
            "Employee.Department.NotFound" => "DepartmentId",
            "Employee.Department.Inactive" => "DepartmentId",
            "Employee.Department.Required" => "DepartmentId",
            "Employee.Position.NotFound" => "PositionId",
            "Employee.Position.Inactive" => "PositionId",
            "Employee.Position.Required" => "PositionId",
            "Employee.FullName.Required" => "FullName",
            _ => null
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