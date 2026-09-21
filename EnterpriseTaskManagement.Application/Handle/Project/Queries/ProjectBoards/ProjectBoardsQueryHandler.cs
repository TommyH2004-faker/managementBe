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
    private readonly IKanbanBoardRepository kanbanBoardRepository;

    public ProjectBoardsQueryHandler(IKanbanBoardRepository kanbanBoardRepository)
    {
        this.kanbanBoardRepository = kanbanBoardRepository;
    }

    public async Task<Result<IReadOnlyList<BoardSummary>>> Handle(
        ProjectBoardsQuery request,
        CancellationToken cancellationToken)
    {
        

        var boards = await kanbanBoardRepository.GetBoardsAsync(
            request.ProjectId,
            cancellationToken);
           

        return Result.Success(boards);
    }
}
