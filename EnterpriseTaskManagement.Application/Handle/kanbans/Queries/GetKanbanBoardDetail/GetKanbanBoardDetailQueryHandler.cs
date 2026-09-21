using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.kanbans.Queries.GetKanbanBoardDetail;

public sealed class GetKanbanBoardDetailQueryHandler
    : IRequestHandler<
        GetKanbanBoardDetailQuery,
        Result<BoardDetail>>
{
    private readonly IKanbanBoardRepository kanbanBoardRepository;

    public GetKanbanBoardDetailQueryHandler(
        IKanbanBoardRepository kanbanBoardRepository)
    {
        this.kanbanBoardRepository = kanbanBoardRepository;
    }

    public async Task<Result<BoardDetail>> Handle(
        GetKanbanBoardDetailQuery request,
        CancellationToken cancellationToken)
    {
        var exists = await kanbanBoardRepository.ExistsAsync(
            request.ProjectId,
            cancellationToken);

        if (!exists)
        {
            return Result.Failure<BoardDetail>(
                ProjectErrors.ProjectNotFound);
        }

        var board =
            await kanbanBoardRepository.GetBoardDetailAsync(
                request.ProjectId,
                request.BoardId,
                cancellationToken);

        return board is not null
            ? Result.Success(board)
            : Result.Failure<BoardDetail>(
                CommonErrors.Validation);
    }
}