using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.Login;

public record LoginCommand(
    string Username, 
    string Password, 
    string? IpAddress = "127.0.0.1") : IRequest<Result<LoginResponse>>;