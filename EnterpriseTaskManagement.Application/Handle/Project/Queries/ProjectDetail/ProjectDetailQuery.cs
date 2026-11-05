using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Common.Authorization;
using MediatR;

using ProjectDetailResponse = EnterpriseTaskManagement.Application.Features.Projects.ProjectDetail;
namespace EnterpriseTaskManagement.Application.Features.Projects.Queries.ProjectDetail;

[AuthorizePermission(PermissionConstants.Project.ViewDetail)]
public sealed record ProjectDetailQuery(Guid ProjectId) : IRequest<Result<ProjectDetailResponse>>;
