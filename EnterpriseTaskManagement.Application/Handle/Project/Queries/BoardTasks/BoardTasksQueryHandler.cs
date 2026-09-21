using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Application.Features.Projects.Queries.BoardTasks;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Project.Queries.BoardTasks;

public sealed class BoardTasksQueryHandler : IRequestHandler<BoardTasksQuery, Result<IReadOnlyList<TaskCard>>>
{
    private readonly IKanbanBoardRepository kanbanBoardRepository;

    public BoardTasksQueryHandler(IKanbanBoardRepository kanbanBoardRepository)
    {
        this.kanbanBoardRepository = kanbanBoardRepository;
    }

    public async Task<Result<IReadOnlyList<TaskCard>>> Handle(
        BoardTasksQuery request,
        CancellationToken cancellationToken)
    {
        if (!await kanbanBoardRepository.BoardExistsAsync(request.ProjectId, request.BoardId, cancellationToken))
        {
            return Result.Failure<IReadOnlyList<TaskCard>>(ProjectErrors.BoardNotFound);
        }

        var tasks = await kanbanBoardRepository.GetBoardTasksAsync(
            request.ProjectId,
            request.BoardId,
            cancellationToken);
        return Result.Success(tasks);
        
    }
}
