using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.ResetPassword;

public record ResetPasswordCommand(
    string Token,
    string NewPassword
) : IRequest<Result>;
