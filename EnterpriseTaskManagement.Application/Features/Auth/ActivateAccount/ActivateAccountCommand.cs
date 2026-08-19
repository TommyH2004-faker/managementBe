using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.ActivateAccount;

public record ActivateAccountCommand(
    string Token
) : IRequest<Result>;
