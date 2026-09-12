using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.ForgotPassword;


public sealed record ForgotPasswordCommand(
    string Email) : IRequest<Result>;
