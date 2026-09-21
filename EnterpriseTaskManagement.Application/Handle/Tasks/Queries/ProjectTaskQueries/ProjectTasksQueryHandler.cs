using EnterpriseTaskManagement.Application.Features.Projects;

using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Queries.ProjectTaskQueries;

public sealed class ProjectTasksQueryHandler
    : IRequestHandler<ProjectTasksQuery, Result<IReadOnlyList<TaskCard>>>
{
    private readonly IKanbanBoardRepository _kanbanBoardRepository;

    public ProjectTasksQueryHandler(
        IKanbanBoardRepository kanbanBoardRepository)
    {
        _kanbanBoardRepository = kanbanBoardRepository;
    }

    public async Task<Result<IReadOnlyList<TaskCard>>> Handle(
        ProjectTasksQuery request,
        CancellationToken cancellationToken)
    {
        var tasks = await _kanbanBoardRepository.GetProjectTasksAsync(
            request.ProjectId,
            cancellationToken);

        return Result.Success(tasks);
    }
}