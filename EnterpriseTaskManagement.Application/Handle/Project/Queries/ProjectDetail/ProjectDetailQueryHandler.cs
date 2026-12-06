using EnterpriseTaskManagement.Application.Abstractions.Authorization;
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
    private readonly IProjectAccessService? _projectAccessService;

    public ProjectDetailQueryHandler(
        IProjectRepository projectRepository,
        IProjectAccessService? projectAccessService = null)
    {
        _projectRepository = projectRepository;
        _projectAccessService = projectAccessService;
    }

    public async Task<Result<ProjectDetailResponse>> Handle(
        ProjectDetailQuery request,
        CancellationToken cancellationToken)
    {
        if (_projectAccessService is not null &&
            !await _projectAccessService.CanAccessAsync(request.ProjectId, ProjectAction.View, cancellationToken))
        {
            return Result.Failure<ProjectDetailResponse>(ProjectErrors.ProjectAccessDenied);
        }

        var project = await _projectRepository.GetDetailAsync(
            request.ProjectId,
            cancellationToken);

        return project is not null
            ? Result.Success(project)
            : Result.Failure<ProjectDetailResponse>(ProjectErrors.ProjectNotFound);
    }
}
