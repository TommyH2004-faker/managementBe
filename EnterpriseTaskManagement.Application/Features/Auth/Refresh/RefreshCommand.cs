using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.Refresh;

public sealed record RefreshTokenCommand(
    string AccessToken,
    string RefreshToken)
    : IRequest<Result<RefreshTokenResponse>>;