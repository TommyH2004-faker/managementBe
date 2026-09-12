using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Application.Features.Projects.Queries.ProjectDetail;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using MediatR;
using ProjectDetailResponse = EnterpriseTaskManagement.Application.Features.Projects.ProjectDetail;

namespace EnterpriseTaskManagement.Application.Handle.Project.Queries.ProjectDetail;

public sealed class ProjectDetailQueryHandler : IRequestHandler<ProjectDetailQuery, Result<ProjectDetailResponse>>
{
    private readonly IProjectRepository _projectRepository;

    public ProjectDetailQueryHandler(IProjectRepository projectRepository)
    {
        _projectRepository = projectRepository;
    }

    public async Task<Result<ProjectDetailResponse>> Handle(
        ProjectDetailQuery request,
        CancellationToken cancellationToken)
    {
        var project = await _projectRepository.GetDetailAsync(
            request.ProjectId,
            cancellationToken);

        return project is not null
            ? Result.Success(project)
            : Result.Failure<ProjectDetailResponse>(ProjectErrors.ProjectNotFound);
    }
}
