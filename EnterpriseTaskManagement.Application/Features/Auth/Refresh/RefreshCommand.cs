using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.Refresh;

public sealed record RefreshTokenCommand(
    string RefreshToken,
    string? AccessToken = null)
    : IRequest<Result<RefreshTokenResponse>>;