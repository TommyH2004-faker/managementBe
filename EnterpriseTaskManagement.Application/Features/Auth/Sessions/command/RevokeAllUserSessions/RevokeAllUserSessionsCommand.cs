using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.Sessions.Command.RevokeAllUserSessions;
[AuthorizePermission(PermissionConstants.Auth.RevokeSession)]
public sealed record RevokeAllUserSessionsCommand(Guid UserId)
    : IRequest<Result<int>>;