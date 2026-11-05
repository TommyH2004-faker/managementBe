using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Common.Authorization;
using MediatR;
using ProjectStatisticsResponse = EnterpriseTaskManagement.Application.Features.Projects.ProjectStatistics;

namespace EnterpriseTaskManagement.Application.Features.Projects.Queries.ProjectStatistics;

[AuthorizePermission(PermissionConstants.Project.ViewStatistic)]
public sealed record ProjectStatisticsQuery(Guid ProjectId) : IRequest<Result<ProjectStatisticsResponse>>;
