using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.Sessions.Command.RevokeSession;
public sealed record RevokeSessionCommand(Guid SessionId)
    : IRequest<Result>;