using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.Logout;

public sealed record LogoutCommand(
    string RawRefreshToken,
    string IpAddress) : IRequest<Result>;
