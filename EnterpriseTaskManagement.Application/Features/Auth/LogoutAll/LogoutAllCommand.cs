using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.LogoutAll;

public sealed record LogoutAllCommand(
    Guid UserId,
    string IpAddress) : IRequest<Result>;
