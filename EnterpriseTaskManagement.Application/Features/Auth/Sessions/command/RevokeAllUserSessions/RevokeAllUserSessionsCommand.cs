using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;
namespace EnterpriseTaskManagement.Application.Features.Auth.Sessions.Command.RevokeAllUserSessions;
public sealed record RevokeAllUserSessionsCommand(Guid UserId)
    : IRequest<Result<int>>;