using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.VerifyEmail;

public sealed record VerifyEmailCommand(
    string Email,
    string Code) : IRequest<Result>;