using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Permissions.Command.DeletePermission;

[AuthorizePermission(PermissionConstants.Permission.Delete)]
public record DeletePermissionCommand(Guid Id) : IRequest<Result>;
