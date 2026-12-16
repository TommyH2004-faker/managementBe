using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EnterpriseTaskManagement.API.Filters;

public class GlobalExceptionFilter : IExceptionFilter
{
    private readonly ILogger<GlobalExceptionFilter> _logger;
    private readonly IWebHostEnvironment _env;

    public GlobalExceptionFilter(
        ILogger<GlobalExceptionFilter> logger,
        IWebHostEnvironment env)
    {
        _logger = logger;
        _env = env;
    }

    public void OnException(ExceptionContext context)
    {
        // FluentValidation
        if (context.Exception is ValidationException validationException)
        {
            var errors = validationException.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(e => e.ErrorMessage)
                          .Distinct()
                          .ToArray());

            _logger.LogWarning(
                "Validation failed: {@Errors}",
                errors);

            context.Result = new BadRequestObjectResult(new
            {
                status = StatusCodes.Status400BadRequest,
                errorCode = "VALIDATION_ERROR",
                message = "Dữ liệu không hợp lệ.",
                errors,
                traceId = context.HttpContext.TraceIdentifier
            });

            context.ExceptionHandled = true;
            return;
        }

        // Unauthorized
        if (context.Exception is UnauthorizedAccessException ex)
        {
            context.Result = new ObjectResult(new
            {
                status = StatusCodes.Status401Unauthorized,
                errorCode = "UNAUTHORIZED",
                message = ex.Message,
                traceId = context.HttpContext.TraceIdentifier
            })
            {
                StatusCode = StatusCodes.Status401Unauthorized
            };

            context.ExceptionHandled = true;
            return;
        }

        // Optimistic Concurrency Conflict (2 người cùng sửa 1 bản ghi cùng lúc)
        if (context.Exception is DbUpdateConcurrencyException concurrencyEx)
        {
            _logger.LogWarning(
                concurrencyEx,
                "Optimistic concurrency conflict detected on {Path}.",
                context.HttpContext.Request.Path);

            context.Result = new ObjectResult(new
            {
                status = StatusCodes.Status409Conflict,
                errorCode = "CONCURRENCY_CONFLICT",
                message = "Dữ liệu này vừa được một thành viên khác cập nhật. Hệ thống đã đồng bộ lại phiên bản mới nhất, vui lòng kiểm tra và thao tác lại.",
                traceId = context.HttpContext.TraceIdentifier
            })
            {
                StatusCode = StatusCodes.Status409Conflict
            };

            context.ExceptionHandled = true;
            return;
        }

        // PostgreSQL Unique Constraint Violation (23505) khi 2 request tạo trùng mã/tên cùng thời điểm
        if (context.Exception is DbUpdateException dbUpdateEx &&
            dbUpdateEx.GetBaseException() is PostgresException pgEx &&
            pgEx.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            _logger.LogWarning(
                pgEx,
                "PostgreSQL unique constraint violation ({Constraint}) on {Path}.",
                pgEx.ConstraintName,
                context.HttpContext.Request.Path);

            context.Result = new ObjectResult(new
            {
                status = StatusCodes.Status409Conflict,
                errorCode = "DUPLICATE_RECORD",
                message = "Dữ liệu bị trùng lặp (mã hoặc tên đã tồn tại trong hệ thống). Vui lòng kiểm tra lại.",
                traceId = context.HttpContext.TraceIdentifier
            })
            {
                StatusCode = StatusCodes.Status409Conflict
            };

            context.ExceptionHandled = true;
            return;
        }

        // Các exception còn lại
        _logger.LogError(
            context.Exception, 
            "Unhandled exception: {Message}",
            context.Exception.Message);

        // Trong development: trả về lỗi thật để dễ debug
        var isDev = _env.IsDevelopment();
        var exception = context.Exception;

        context.Result = new ObjectResult(new
        {
            status = StatusCodes.Status500InternalServerError,
            errorCode = "INTERNAL_SERVER_ERROR",
            message = isDev
                ? $"{exception.GetType().Name}: {exception.Message}"
                : "Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau.",
            detail = isDev ? exception.InnerException?.Message : null,
            stackTrace = isDev ? exception.StackTrace : null,
            traceId = context.HttpContext.TraceIdentifier
        })
        {
            StatusCode = StatusCodes.Status500InternalServerError
        };

        context.ExceptionHandled = true;
    }
}