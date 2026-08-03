using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.Refresh;

public sealed record RefreshCommand(
    string RawRefreshToken,
    string XsrfHeader,
    string IpAddress) : IRequest<Result<EnterpriseTaskManagement.Application.Features.Auth.Login.LoginResponse>>;
