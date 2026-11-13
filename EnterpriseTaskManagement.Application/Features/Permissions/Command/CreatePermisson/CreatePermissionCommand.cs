using EnterpriseTaskManagement.Application.Authorization.Permissions.DTOs;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Permissions.Command.CreatePermisson;

[AuthorizePermission(PermissionConstants.Permission.Create)]
public record CreatePermissionCommand(
    string Code,
    string module,
    string action,
    string displayName,
    string description) : IRequest<Result<PermissionResponse>>;
