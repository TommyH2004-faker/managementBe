using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Users.Command.UpdateUserCommand;

[AuthorizePermission(PermissionConstants.User.Update)]
public sealed record UpdateUserAccessCommand(
    Guid UserId,
    string Username,
    string Email,
    string FullName,
    int Status,
    IReadOnlyCollection<Guid> RoleIds,
    IReadOnlyDictionary<Guid, IReadOnlyCollection<Guid>> RolePermissions
) : IRequest<Result>;