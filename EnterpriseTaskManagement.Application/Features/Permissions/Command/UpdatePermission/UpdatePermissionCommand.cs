using EnterpriseTaskManagement.Application.Authorization.Permissions.DTOs;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Permissions.Command.UpdatePermission;

[AuthorizePermission(PermissionConstants.Permission.Update)]
public record UpdatePermissionCommand(
    Guid Id,
    string Module,
    string Action,
    string DisplayName,
    string Description) : IRequest<Result<PermissionResponse>>;
