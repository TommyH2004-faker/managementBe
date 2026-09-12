using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Application.Features.Projects.Queries.ProjectStatistics;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using MediatR;
using ProjectStatisticsResponse = EnterpriseTaskManagement.Application.Features.Projects.ProjectStatistics;

namespace EnterpriseTaskManagement.Application.Handle.Project.Queries.ProjectStatistics;

public sealed class ProjectStatisticsQueryHandler : IRequestHandler<ProjectStatisticsQuery, Result<ProjectStatisticsResponse>>
{
    private readonly IProjectRepository _projectRepository;

    public ProjectStatisticsQueryHandler(IProjectRepository projectRepository)
    {
        _projectRepository = projectRepository;
    }

    public async Task<Result<ProjectStatisticsResponse>> Handle(
        ProjectStatisticsQuery request,
        CancellationToken cancellationToken)
    {
        var statistics = await _projectRepository.GetStatisticsAsync(
            request.ProjectId,
            cancellationToken);

        return statistics is not null
            ? Result.Success(statistics)
            : Result.Failure<ProjectStatisticsResponse>(ProjectErrors.ProjectNotFound);
    }
}
