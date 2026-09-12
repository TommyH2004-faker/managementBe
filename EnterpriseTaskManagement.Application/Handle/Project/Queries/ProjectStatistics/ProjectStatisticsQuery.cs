using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;
using ProjectStatisticsResponse = EnterpriseTaskManagement.Application.Features.Projects.ProjectStatistics;

namespace EnterpriseTaskManagement.Application.Features.Projects.Queries.ProjectStatistics;

public sealed record ProjectStatisticsQuery(Guid ProjectId) : IRequest<Result<ProjectStatisticsResponse>>;
