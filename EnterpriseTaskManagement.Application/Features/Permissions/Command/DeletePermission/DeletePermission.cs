using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;
namespace EnterpriseTaskManagement.Application.Features.Permissions.Command.DeletePermission;
public record DeletePermissionCommand(Guid Id) : IRequest<Result>;