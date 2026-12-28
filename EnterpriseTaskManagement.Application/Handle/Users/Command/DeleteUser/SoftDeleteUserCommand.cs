using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Users.Command.DeleteUser;

[AuthorizePermission(PermissionConstants.User.Delete)]
public sealed record SoftDeleteUserCommand(Guid UserId) : IRequest<Result>;
