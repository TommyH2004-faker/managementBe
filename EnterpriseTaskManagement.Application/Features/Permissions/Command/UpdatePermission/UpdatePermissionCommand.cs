using EnterpriseTaskManagement.Application.Authorization.Permissions.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;
namespace EnterpriseTaskManagement.Application.Features.Permissions.Command.UpdatePermission;
public record UpdatePermissionCommand(
    Guid Id,
    string Module,
    string Action,
    string DisplayName,
    string Description) : IRequest<Result<PermissionResponse>>;