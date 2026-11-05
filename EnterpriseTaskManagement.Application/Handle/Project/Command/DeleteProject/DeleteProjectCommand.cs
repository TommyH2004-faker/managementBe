using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Common.Authorization;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Projects.Commands.DeleteProject;

[AuthorizePermission(PermissionConstants.Project.Delete)]
public sealed record DeleteProjectCommand(Guid ProjectId) : IRequest<Result>;
