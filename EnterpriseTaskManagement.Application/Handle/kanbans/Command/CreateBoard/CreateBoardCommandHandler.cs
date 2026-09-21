
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Handle.kanbans.Command.CreateBoard;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.Kanban;
using EnterpriseTaskManagement.Domain.Enums.KanbanEnum;

using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.kanbans.Command.CreateBoard;

public sealed class CreateBoardCommandHandler
    : IRequestHandler<CreateBoardCommand, Result<KanbanBoardSummaryDto>>
{
    private readonly IKanbanBoardRepository _kanbanBoardRepository;
    private readonly IProjectRepository _projectRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateBoardCommandHandler(
        IKanbanBoardRepository kanbanBoardRepository,
        IProjectRepository projectRepository,
        IUnitOfWork unitOfWork)
    {
        _kanbanBoardRepository = kanbanBoardRepository;
        _projectRepository = projectRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<KanbanBoardSummaryDto>> Handle(
        CreateBoardCommand request,
        CancellationToken cancellationToken)
    {
        // 1. Kiểm tra project tồn tại
        var projectExists = await _projectRepository.ExistsAsync(
            request.ProjectId,
            cancellationToken);

        if (!projectExists)
        {
            return Result.Failure<KanbanBoardSummaryDto>(
                ProjectErrors.ProjectNotFound);
        }

       var boardResult = KanbanBoard.Create(
            request.ProjectId,
            request.Name,
            request.Description ?? string.Empty);

        if (boardResult.IsFailure)
        {
            return Result.Failure<KanbanBoardSummaryDto>(
                boardResult.Error);
        }

        var board = boardResult.Value!;

        var columnResult = board.CreateDefaultColumns();

        if (columnResult.IsFailure)
        {
            return Result.Failure<KanbanBoardSummaryDto>(
                columnResult.Error);
        }

        await _kanbanBoardRepository.AddAsync(
            board,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        var dto = new KanbanBoardSummaryDto
        {
            Id = board.Id,
            ProjectId = board.ProjectId,
            Name = board.Name,
            Description = board.Description,
            IsDefault = board.IsDefault,
            ColumnCount = board.Columns.Count,
            TaskCount = 0
        };

        return Result.Success(dto);
    }
}

