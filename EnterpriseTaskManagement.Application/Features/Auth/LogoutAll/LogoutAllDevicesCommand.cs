using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;
namespace EnterpriseTaskManagement.Application.Features.Auth.LogoutAll;
public sealed record LogoutAllDevicesCommand(
    Guid UserId,
    string? Reason = null)
    : IRequest<Result>;