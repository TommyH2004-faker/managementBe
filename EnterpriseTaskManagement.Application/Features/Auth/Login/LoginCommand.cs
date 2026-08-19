using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.Login;

public record LoginCommand(
    string Username,
    string Password

) : IRequest<Result<LoginResponse>>;
