using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Application.Features.Projects.Queries.ProjectBoards;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Project.Queries.ProjectBoards;

public sealed class ProjectBoardsQueryHandler : IRequestHandler<ProjectBoardsQuery, Result<IReadOnlyList<BoardSummary>>>
{
    private readonly IProjectRepository _projectRepository;

    public ProjectBoardsQueryHandler(IProjectRepository projectRepository)
    {
        _projectRepository = projectRepository;
    }

    public async Task<Result<IReadOnlyList<BoardSummary>>> Handle(
        ProjectBoardsQuery request,
        CancellationToken cancellationToken)
    {
        if (!await _projectRepository.ExistsAsync(request.ProjectId, cancellationToken))
        {
            return Result.Failure<IReadOnlyList<BoardSummary>>(ProjectErrors.ProjectNotFound);
        }

        var boards = await _projectRepository.GetBoardsAsync(
            request.ProjectId,
            cancellationToken);

        return Result.Success(boards);
    }
}
