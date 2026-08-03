using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Permissions.GetPermissions;

public record GetPermissionsQuery() : IRequest<Result<IEnumerable<PermissionResponse>>>;
