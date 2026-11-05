using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Common.Authorization;
using MediatR;
using ProjectProgressResponse = EnterpriseTaskManagement.Application.Features.Projects.ProjectProgress;

namespace EnterpriseTaskManagement.Application.Features.Projects.Queries.ProjectProgress;

[AuthorizePermission(PermissionConstants.Project.ViewDetail)]
public sealed record ProjectProgressQuery(Guid ProjectId) : IRequest<Result<ProjectProgressResponse>>;
