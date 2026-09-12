using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Application.Features.Projects.Queries.ProjectList;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Project.Queries.ProjectList;

public sealed class ProjectListQueryHandler : IRequestHandler<ProjectListQuery, Result<ProjectPage>>
{
    private readonly IProjectRepository _projectRepository;

    public ProjectListQueryHandler(IProjectRepository projectRepository)
    {
        _projectRepository = projectRepository;
    }

    public async Task<Result<ProjectPage>> Handle(
        ProjectListQuery request,
        CancellationToken cancellationToken)
    {
        var projects = await _projectRepository.GetPageAsync(
            request,
            cancellationToken);

        return Result.Success(projects);
    }
}
