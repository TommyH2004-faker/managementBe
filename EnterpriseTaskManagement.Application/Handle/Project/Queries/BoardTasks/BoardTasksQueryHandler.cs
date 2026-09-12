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
    private readonly IProjectRepository _projectRepository;

    public BoardTasksQueryHandler(IProjectRepository projectRepository)
    {
        _projectRepository = projectRepository;
    }

    public async Task<Result<IReadOnlyList<TaskCard>>> Handle(
        BoardTasksQuery request,
        CancellationToken cancellationToken)
    {
        if (!await _projectRepository.BoardExistsAsync(request.BoardId, cancellationToken))
        {
            return Result.Failure<IReadOnlyList<TaskCard>>(ProjectErrors.BoardNotFound);
        }

        var tasks = await _projectRepository.GetBoardTasksAsync(
            request.BoardId,
            cancellationToken);

        return Result.Success(tasks);
    }
}
