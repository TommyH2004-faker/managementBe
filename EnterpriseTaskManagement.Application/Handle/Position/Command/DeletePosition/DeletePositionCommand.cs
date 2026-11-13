using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Position.Command.DeletePosition;

[AuthorizePermission(PermissionConstants.Position.Delete)]
public record DeletePositionCommand(Guid Id) : IRequest<Result>;
