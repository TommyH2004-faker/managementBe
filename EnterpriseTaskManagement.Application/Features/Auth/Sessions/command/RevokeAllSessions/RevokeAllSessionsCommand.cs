
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.Sessions.Command.RevokeAllSessions;

public sealed record RevokeAllSessionsCommand
    : IRequest<Result<int>>;
