using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using MediatR;
using Microsoft.Extensions.Logging;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CreateTask;

public sealed class CreateTaskCommandHandler
    : IRequestHandler<CreateTaskCommand, Result<TaskCard>>
{
    private readonly IProjectRepository _projectRepository;
    private readonly IKanbanBoardRepository _boardRepository;
    private readonly IKanbanColumnRepository _columnRepository;
    private readonly ITaskItemRepository _taskRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<CreateTaskCommandHandler> _logger;

    public CreateTaskCommandHandler(
        IProjectRepository projectRepository,
        IKanbanBoardRepository boardRepository,
        IKanbanColumnRepository columnRepository,
        ITaskItemRepository taskRepository,
        IUnitOfWork unitOfWork,
        ILogger<CreateTaskCommandHandler> logger,
        ICurrentUser currentUser)
    {
        _projectRepository = projectRepository;
        _boardRepository = boardRepository;
        _columnRepository = columnRepository;
        _taskRepository = taskRepository;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _logger = logger;
    }

    public async Task<Result<TaskCard>> Handle(
        CreateTaskCommand request,
        CancellationToken cancellationToken)
    {
        // =========================================================
        // 1. Lấy ReporterId từ JWT
        // =========================================================

        if (_currentUser.UserId is not Guid reporterId ||
            reporterId == Guid.Empty)
        {
            return Result.Failure<TaskCard>(
                CommonErrors.Unauthorized);
        }

        // =========================================================
        // 2. Kiểm tra Project
        // =========================================================

        if (!await _projectRepository.ExistsAsync(
                request.ProjectId,
                cancellationToken))
        {
            return Result.Failure<TaskCard>(
                ProjectErrors.ProjectNotFound);
        }

        // =========================================================
        // 3. Kiểm tra Board thuộc Project
        // =========================================================

        if (!await _boardRepository.ExistsInProjectAsync(
                request.BoardId,
                request.ProjectId,
                cancellationToken))
        {
            return Result.Failure<TaskCard>(
                CommonErrors.Validation);
        }

        // =========================================================
        // 4. Kiểm tra Column thuộc Board
        // =========================================================

        var column = await _columnRepository.GetByIdAsync(
            request.ColumnId,
            cancellationToken);

        if (column is null ||
            column.BoardId != request.BoardId ||
            !column.IsActive)
        {
            return Result.Failure<TaskCard>(
                CommonErrors.Validation);
        }

        // =========================================================
        // 5. Kiểm tra WIP Limit
        // =========================================================

        if (column.WipLimit > 0)
        {
            var currentCount =
                await _columnRepository.CountTasksAsync(
                    column.Id,
                    cancellationToken);

            if (currentCount >= column.WipLimit)
            {
                return Result.Failure<TaskCard>(
                    CommonErrors.Validation);
            }
        }

        // =========================================================
        // 6. Validate StartDate / DueDate
        // =========================================================

        if (request.StartDate.HasValue &&
            request.DueDate.HasValue &&
            request.DueDate.Value.Date <
            request.StartDate.Value.Date)
        {
            return Result.Failure<TaskCard>(
                CommonErrors.Validation);
        }

        // =========================================================
        // 7. Validate DueDate
        // =========================================================

        if (request.DueDate.HasValue)
        {
            var today = DateTime.UtcNow.Date;

            if (request.DueDate.Value.Date < today)
            {
                return Result.Failure<TaskCard>(
                    CommonErrors.Validation);
            }
        }

        // =========================================================
        // 8. Validate Story Point
        // =========================================================

        if (request.StoryPoint < 0)
        {
            return Result.Failure<TaskCard>(
                CommonErrors.Validation);
        }

        // =========================================================
        // 9. Validate Estimate Hour
        // =========================================================

        if (request.EstimateHour < 0)
        {
            return Result.Failure<TaskCard>(
                CommonErrors.Validation);
        }

        // =========================================================
        // 10. Lấy Position tiếp theo
        // =========================================================

        var position =
            await _taskRepository.GetNextPositionAsync(
                request.ColumnId,
                cancellationToken);

        // =========================================================
        // 11. Xác định Status theo Column
        // =========================================================

        var status = column.ColumnType switch
        {
            Domain.Enums.KanbanEnum.ColumnType.Todo
                => Domain.Enums.TaskManagementEnum.TaskStatus.Todo,

            Domain.Enums.KanbanEnum.ColumnType.InProgress
                => Domain.Enums.TaskManagementEnum.TaskStatus.InProgress,

            Domain.Enums.KanbanEnum.ColumnType.Review
                => Domain.Enums.TaskManagementEnum.TaskStatus.Review,

            Domain.Enums.KanbanEnum.ColumnType.Done
                => Domain.Enums.TaskManagementEnum.TaskStatus.Done,

            _ => Domain.Enums.TaskManagementEnum.TaskStatus.Todo
        };

        // =========================================================
        // 12. Tạo Task
        //
        // ReporterId lấy từ JWT
        // StartDate / DueDate lấy từ request
        // =========================================================

        var taskResult = TaskItem.Create(
            request.ProjectId,
            request.BoardId,
            request.ColumnId,
            request.Title,
            request.Description,
            request.TaskType,
            request.Priority,
            reporterId,
            request.StartDate,
            request.DueDate);

        if (taskResult.IsFailure)
        {
            return Result.Failure<TaskCard>(
                taskResult.Error);
        }

        var task = taskResult.Value!;

        // =========================================================
        // 13. DEBUG
        // =========================================================

        _logger.LogInformation(
            "[CREATE TASK] ReporterId = {ReporterId}",
            reporterId);

        _logger.LogInformation(
            "[CREATE TASK] StartDate = {StartDate}, Kind = {Kind}",
            request.StartDate,
            request.StartDate?.Kind);

        _logger.LogInformation(
            "[CREATE TASK] DueDate = {DueDate}, Kind = {Kind}",
            request.DueDate,
            request.DueDate?.Kind);

        _logger.LogInformation(
            "[CREATE TASK] StoryPoint = {StoryPoint}",
            request.StoryPoint);

        _logger.LogInformation(
            "[CREATE TASK] EstimateHour = {EstimateHour}",
            request.EstimateHour);

        // =========================================================
        // 14. Set Story Point
        // =========================================================

        var storyPointResult =
            task.SetStoryPoint(request.StoryPoint);

        if (storyPointResult.IsFailure)
        {
            return Result.Failure<TaskCard>(
                storyPointResult.Error);
        }

        // =========================================================
        // 15. Set Estimate Hour
        // =========================================================

        var estimateResult =
            task.Estimate(request.EstimateHour);

        if (estimateResult.IsFailure)
        {
            return Result.Failure<TaskCard>(
                estimateResult.Error);
        }

        // =========================================================
        // 16. Set Position
        // =========================================================

        var positionResult =
            task.SetPosition(position);

        if (positionResult.IsFailure)
        {
            return Result.Failure<TaskCard>(
                positionResult.Error);
        }

        // =========================================================
        // 17. Set Status
        // =========================================================

        var statusResult =
            task.ChangeStatus(status);

        if (statusResult.IsFailure)
        {
            return Result.Failure<TaskCard>(
                statusResult.Error);
        }

        // =========================================================
        // 18. Add Task
        // =========================================================

        await _taskRepository.AddAsync(
            task,
            cancellationToken);

        // =========================================================
        // 19. Save Database
        // =========================================================

        _logger.LogInformation(
            "[CREATE TASK] Before Save");
        
        _logger.LogInformation(
            "[CREATE TASK] StartDate = {StartDate}, Kind = {Kind}",
            task.StartDate,
            task.StartDate?.Kind);

        _logger.LogInformation(
            "[CREATE TASK] DueDate = {DueDate}, Kind = {Kind}",
            task.DueDate,
            task.DueDate?.Kind);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        // =========================================================
        // 20. Mapping Task -> TaskCard
        // =========================================================

        var result = new TaskCard
        {
            Id = task.Id,

            ProjectId = task.ProjectId,
            BoardId = task.BoardId,
            ColumnId = task.ColumnId,

            Title = task.Title,
            Description = task.Description,

            TaskType = task.TaskType.ToString(),
            Priority = task.Priority.ToString(),
            Status = task.Status.ToString(),

            Position = task.Position,
            Progress = task.Progress,

            StoryPoint = task.StoryPoint,
            EstimateHour = task.EstimateHour,

            StartDate = task.StartDate,
            DueDate = task.DueDate,

            ReporterId = reporterId,

            IsArchived = task.IsArchived,
            CreatedAt = task.CreatedAt
        };

        return Result.Success(result);
    }
}