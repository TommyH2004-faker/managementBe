using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Application.Features.Projects.Queries.ProjectProgress;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using MediatR;
using ProjectProgressResponse = EnterpriseTaskManagement.Application.Features.Projects.ProjectProgress;

namespace EnterpriseTaskManagement.Application.Handle.Project.Queries.ProjectProgress;

public sealed class ProjectProgressQueryHandler : IRequestHandler<ProjectProgressQuery, Result<ProjectProgressResponse>>
{
    private readonly IProjectRepository _projectRepository;

    public ProjectProgressQueryHandler(IProjectRepository projectRepository)
    {
        _projectRepository = projectRepository;
    }

    public async Task<Result<ProjectProgressResponse>> Handle(
        ProjectProgressQuery request,
        CancellationToken cancellationToken)
    {
        var progress = await _projectRepository.GetProgressAsync(
            request.ProjectId,
            cancellationToken);

        return progress is not null
            ? Result.Success(progress)
            : Result.Failure<ProjectProgressResponse>(ProjectErrors.ProjectNotFound);
    }
}
