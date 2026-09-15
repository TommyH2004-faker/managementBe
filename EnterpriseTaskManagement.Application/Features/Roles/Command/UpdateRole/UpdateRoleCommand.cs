using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Roles.Command.UpdateRole;

public record UpdateRoleCommand(
    Guid Id,
    string Code,
    string DisplayName,
    string Description
) : IRequest<Result>;