using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Application.Features.Projects.Queries.BoardDetail;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using MediatR;
using BoardDetailResponse = EnterpriseTaskManagement.Application.Features.Projects.BoardDetail;

namespace EnterpriseTaskManagement.Application.Handle.Project.Queries.BoardDetail;

public sealed class BoardDetailQueryHandler : IRequestHandler<BoardDetailQuery, Result<BoardDetailResponse>>
{
    private readonly IKanbanBoardRepository kanbanBoardRepository;
    public BoardDetailQueryHandler(IKanbanBoardRepository kanbanBoardRepository)
    {
        this.kanbanBoardRepository = kanbanBoardRepository;
    }

    public async Task<Result<BoardDetailResponse>> Handle(
        BoardDetailQuery request,
        CancellationToken cancellationToken)
    {
        var board = await kanbanBoardRepository.GetBoardDetailAsync(
            request.ProjectId,
            request.BoardId,
            cancellationToken);

        return board is not null
            ? Result.Success(board)
            : Result.Failure<BoardDetailResponse>(ProjectErrors.BoardNotFound);
    }
}
