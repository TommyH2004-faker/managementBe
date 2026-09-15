using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;
namespace EnterpriseTaskManagement.Application.Features.Roles.Command.DeleteRole;
public record DeleteRoleCommand(Guid RoleId) : IRequest<Result>;