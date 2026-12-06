
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Handle.kanbans.Command.CreateBoard;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.Kanban;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Services;

using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.kanbans.Command.CreateBoard;

public sealed class CreateBoardCommandHandler
    : IRequestHandler<CreateBoardCommand, Result<KanbanBoardSummaryDto>>
{
    private readonly IKanbanBoardRepository _kanbanBoardRepository;
    private readonly IProjectRepository _projectRepository;
    private readonly IProjectAccessService _projectAccessService;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditTrail _audit;
    private readonly IActivityTrail _activity;

    public CreateBoardCommandHandler(
        IKanbanBoardRepository kanbanBoardRepository,
        IProjectRepository projectRepository,
        IProjectAccessService projectAccessService,
        ICurrentUser currentUser,
        IAuditTrail audit,
        IActivityTrail activity,
        IUnitOfWork unitOfWork)
    {
        _kanbanBoardRepository = kanbanBoardRepository;
        _projectRepository = projectRepository;
        _projectAccessService = projectAccessService;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
        _audit = audit;
        _activity = activity;
    }

    public async Task<Result<KanbanBoardSummaryDto>> Handle(
        CreateBoardCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not Guid currentUserId || currentUserId == Guid.Empty)
        {
            return Result.Failure<KanbanBoardSummaryDto>(CommonErrors.Unauthorized);
        }

        // 1. Kiểm tra project tồn tại & quyền tạo Board (Chỉ Admin hoặc PM của dự án)
        var project = await _projectRepository.GetByIdAsync(
            request.ProjectId,
            cancellationToken);

        if (project is null || project.IsDeleted)
        {
            return Result.Failure<KanbanBoardSummaryDto>(
                ProjectErrors.ProjectNotFound);
        }

        bool isAdmin = _currentUser.IsAdmin;
        bool isManager = project.ManagerId == currentUserId ||
                         await _projectAccessService.IsProjectManagerAsync(project.Id, currentUserId, cancellationToken);

        var guardResult = ProjectGuard.EnsureAllowed(project, ProjectOperation.UpdateProject, isAdmin || isManager);
        if (guardResult.IsFailure)
        {
            return Result.Failure<KanbanBoardSummaryDto>(guardResult.Error);
        }

        if (!isAdmin && !isManager)
        {
            return Result.Failure<KanbanBoardSummaryDto>(new Error(
                "Board.CreateForbidden",
                "Chỉ Quản lý dự án hoặc Quản trị viên mới có quyền tạo bảng Kanban mới.",
                ErrorType.Forbidden));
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
            await _audit.RecordAsync(
    AuditModule.ProjectManagement, AuditEntityType.Project, request.ProjectId, AuditAction.Create,
    $"Tạo board '{board.Name}' cho dự án.",
    newValues: new { board.Id, board.Name, board.Description },
    cancellationToken: cancellationToken);
await _activity.RecordAsync(
    ActivityType.Project, request.ProjectId, $"Đã tạo board '{board.Name}'",
    cancellationToken: cancellationToken);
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

