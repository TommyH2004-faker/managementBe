using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Handle.Users.Command.DeleteUser;
using EnterpriseTaskManagement.Application.Handle.Users.Command.UpdateUserCommand;
using EnterpriseTaskManagement.Application.Handle.Users.Queries.GetUserPermissionsQuery;
using EnterpriseTaskManagement.Application.Handle.Users.Queries.GetUserQuery;
using EnterpriseTaskManagement.Application.Handle.Users.Queries.GetUserRoleQueries;
using EnterpriseTaskManagement.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EnterpriseTaskManagement.API.Controllers.Authorization;

[ApiController]
[Route("api/users")]
[Authorize]
public sealed class UserPermissionsController : ControllerBase
{
    private readonly IMediator _mediator;

    public UserPermissionsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("{userId}/permissions")]
    [Authorize(Policy = PermissionConstants.User.View)]
    public async Task<IActionResult> GetUserPermissions(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new GetUserPermissionsQuery(userId),
            cancellationToken);

        if (result.IsFailure)
            return result.Error.Type == ErrorType.Forbidden ? StatusCode(403, result.Error) : BadRequest(result.Error);

        return Ok(result.Value);
    }

    [HttpGet("roles")]
    [Authorize(Policy = PermissionConstants.User.View)]
    public async Task<IActionResult> GetRoles(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new GetUserRolesQuery(userId),
            cancellationToken);

        if (result.IsFailure)
            return result.Error.Type == ErrorType.Forbidden ? StatusCode(403, result.Error) : BadRequest(result.Error);

        return Ok(result);
    }

    [HttpPut("{userId}/access")]
    [Authorize(Policy = PermissionConstants.User.Update)]
    public async Task<IActionResult> UpdateUserAccess(
        Guid userId,
        [FromBody] UpdateUserAccessRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateUserAccessCommand(
            userId,
            request.Username,
            request.Email,
            request.FullName,
            request.Status,
            request.RoleIds,
            request.RolePermissions);

        var result = await _mediator.Send(command, cancellationToken);

        if (result.IsFailure)
        {
            var statusCode = result.Error.Type switch
            {
                ErrorType.Forbidden => StatusCodes.Status403Forbidden,
                ErrorType.NotFound => StatusCodes.Status404NotFound,
                ErrorType.Conflict => StatusCodes.Status409Conflict,
                _ => StatusCodes.Status400BadRequest
            };

            return StatusCode(statusCode, new
            {
                isSuccess = false,
                statusCode,
                code = result.Error.Code,
                errorCode = result.Error.Code,
                message = result.Error.Description
            });
        }

        return Ok(result);
    }

    public sealed record UpdateUserAccessRequest(
        string Username,
        string Email,
        string FullName,
        int Status,
        IReadOnlyCollection<Guid> RoleIds,
        IReadOnlyDictionary<Guid, IReadOnlyCollection<Guid>> RolePermissions
    );

    [HttpGet("/users")]
    [Authorize(Policy = PermissionConstants.User.View)]
    public async Task<IActionResult> GetUsers(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? search = null,
        [FromQuery] string? sortBy = null,
        [FromQuery] bool sortDescending = false,
        CancellationToken cancellationToken = default)
    {
        var query = new GetUsersQuery(
            pageNumber,
            pageSize,
            search,
            sortBy,
            sortDescending);

        var result = await _mediator.Send(query, cancellationToken);

        if (result.IsFailure)
            return result.Error.Type == ErrorType.Forbidden ? StatusCode(403, result.Error) : BadRequest(result.Error);

        return Ok(result.Value);
    }

    [HttpDelete("/users/{userId:guid}")]
    [Authorize(Policy = PermissionConstants.User.Delete)]
    public async Task<IActionResult> SoftDeleteUser(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(
            new SoftDeleteUserCommand(userId),
            cancellationToken);

        if (result.IsFailure)
        {
            var statusCode = result.Error.Type switch
            {
                ErrorType.Forbidden => StatusCodes.Status403Forbidden,
                ErrorType.NotFound => StatusCodes.Status404NotFound,
                ErrorType.Conflict => StatusCodes.Status409Conflict,
                _ => StatusCodes.Status400BadRequest
            };

            return StatusCode(statusCode, new
            {
                isSuccess = false,
                statusCode,
                code = result.Error.Code,
                errorCode = result.Error.Code,
                message = result.Error.Description
            });
        }

        return Ok(new
        {
            isSuccess = true,
            statusCode = StatusCodes.Status200OK,
            message = "Đã xóa mềm tài khoản người dùng thành công."
        });
    }
}