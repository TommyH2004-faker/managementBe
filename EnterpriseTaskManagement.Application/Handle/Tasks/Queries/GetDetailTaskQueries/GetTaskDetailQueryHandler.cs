using EnterpriseTaskManagement.Application.Handle.Tasks.Queries.GetDetailTaskQueries;
using EnterpriseTaskManagement.Application.Handle.Tasks.Query.GetTaskDetail;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Queries.GetDetailTaskQueries;

public sealed class GetTaskDetailQueryHandler
    : IRequestHandler<GetTaskDetailQuery, Result<TaskDetailResponse>>
{
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly IUserRepository _userRepository;

    public GetTaskDetailQueryHandler(
        ITaskItemRepository taskItemRepository,
        IUserRepository userRepository)
    {
        _taskItemRepository = taskItemRepository;
        _userRepository = userRepository;
    }

    public async Task<Result<TaskDetailResponse>> Handle(
        GetTaskDetailQuery request,
        CancellationToken cancellationToken)
    {
        if (request.TaskId == Guid.Empty)
        {
            return Result.Failure<TaskDetailResponse>(
                CommonErrors.Validation);
        }

        var task = await _taskItemRepository.GetByIdAsync(
            request.TaskId,
            cancellationToken);

        if (task is null)
        {
            return Result.Failure<TaskDetailResponse>(
                CommonErrors.NotFound);
        }

        var reporter = await _userRepository.GetByIdAsync(
            task.ReporterId,
            cancellationToken);

        var response = new TaskDetailResponse
        {
            Id = task.Id,

            ProjectId = task.ProjectId,

            BoardId = task.BoardId,

            ColumnId = task.ColumnId,

            ParentTaskId = task.ParentTaskId,

            MilestoneId = task.MilestoneId,

            Title = task.Title,

            Description = task.Description,

            TaskType = task.TaskType,

            Priority = task.Priority,

            Status = task.Status,

            ReporterId = task.ReporterId,

            ReporterName = reporter?.FullName ?? string.Empty,

            Position = task.Position,

            Progress = task.Progress,

            StoryPoint = task.StoryPoint,

            EstimateHour = task.EstimateHour,

            StartDate = task.StartDate,

            DueDate = task.DueDate,

            CompletedDate = task.CompletedDate,

            IsArchived = task.IsArchived,

            CreatedAt = task.CreatedAt,
              // Người được giao task
            AssigneeIds = task.Assignees
                .Where(a => a.IsActive)
                .Select(a => a.EmployeeId)
                .ToList(),

            // Label của task
            LabelIds = task.TaskLabels
                .Where(l => l.IsActive)
                .Select(l => l.LabelId)
                .ToList()
        };
        return Result.Success(response);
    }
}