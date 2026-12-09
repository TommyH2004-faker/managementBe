using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Auth.ResendVerification;

public sealed record ResendVerificationCommand(string EmailOrUsername) : IRequest<Result>;
