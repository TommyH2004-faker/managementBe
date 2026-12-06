using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.Logout;

public sealed record LogoutSingleDeviceCommand(
    Guid? UserId = null,
    Guid? SessionToken = null,
    string? RefreshToken = null,
    string? Reason = null)
    : IRequest<Result>
{
    public LogoutSingleDeviceCommand(
        Guid userId,
        Guid sessionToken,
        string? reason = null)
        : this(userId, sessionToken, null, reason)
    {
    }
}
