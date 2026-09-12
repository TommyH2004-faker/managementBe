using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.Logout;

public sealed record LogoutSingleDeviceCommand(
    Guid UserId,
    Guid SessionToken,
    string? Reason = null)
    : IRequest<Result>;