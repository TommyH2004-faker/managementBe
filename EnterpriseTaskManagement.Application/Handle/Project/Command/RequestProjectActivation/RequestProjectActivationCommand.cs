using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Project.Command.RequestProjectActivation;

[AuthorizePermission(PermissionConstants.Project.ViewDetail)]
public sealed record RequestProjectActivationCommand(Guid ProjectId) : IRequest<Result>;
