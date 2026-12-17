
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.Sessions.Command.RevokeAllSessions;

[AuthorizePermission(PermissionConstants.Auth.RevokeAllSessions)]
public sealed record RevokeAllSessionsCommand
    : IRequest<Result<int>>;
