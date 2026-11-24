using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums;

namespace EnterpriseTaskManagement.Application.Common.Services;

public sealed class TaskScheduleValidator : ITaskScheduleValidator
{
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly ITaskDependencyRepository _dependencyRepository;

    public TaskScheduleValidator(
        ITaskItemRepository taskItemRepository,
        ITaskDependencyRepository dependencyRepository)
    {
        _taskItemRepository = taskItemRepository;
        _dependencyRepository = dependencyRepository;
    }

    public async Task<Result> ValidateTaskScheduleAsync(
        Project project,
        DateTime? startDate,
        DateTime? dueDate,
        bool rejectPastDueDate,
        Guid? currentTaskId = null,
        Guid? parentTaskId = null,
        CancellationToken cancellationToken = default)
    {
        // 1. StartDate <= DueDate
        if (startDate.HasValue && dueDate.HasValue && dueDate.Value.Date < startDate.Value.Date)
        {
            return Result.Failure(new Error(
                "Task.InvalidDateRange",
                "Hạn chót công việc không thể nhỏ hơn ngày bắt đầu.",
                ErrorType.Validation));
        }

        // 2. DueDate không ở trong quá khứ (khi tạo/import)
        if (rejectPastDueDate && dueDate.HasValue && dueDate.Value.Date < DateTime.UtcNow.Date)
        {
            return Result.Failure(new Error(
                "Task.DueDateInPast",
                "Hạn chót công việc không thể ở trong quá khứ.",
                ErrorType.Validation));
        }

        // 3. Nằm trong khoảng [Project.StartDate, Project.EndDate]
        if (startDate.HasValue && startDate.Value.Date < project.StartDate.Date)
        {
            return Result.Failure(new Error(
                "Task.StartDateBeforeProject",
                $"Ngày bắt đầu công việc ({startDate.Value:dd/MM/yyyy}) không thể sớm hơn ngày bắt đầu của dự án ({project.StartDate:dd/MM/yyyy}).",
                ErrorType.Validation));
        }

        if (dueDate.HasValue && project.EndDate.HasValue && dueDate.Value.Date > project.EndDate.Value.Date)
        {
            return Result.Failure(new Error(
                "Task.DueDateAfterProject",
                $"Hạn chót công việc ({dueDate.Value:dd/MM/yyyy}) không được vượt quá ngày kết thúc của dự án ({project.EndDate.Value:dd/MM/yyyy}). Công việc không thể kéo dài hơn dự án.",
                ErrorType.Validation));
        }

        // 4. Ràng buộc Subtask (Cha - Con)
        if (parentTaskId.HasValue && parentTaskId.Value != Guid.Empty)
        {
            if (currentTaskId.HasValue && parentTaskId.Value == currentTaskId.Value)
            {
                return Result.Failure(new Error(
                    "Task.ParentCycle",
                    "Công việc không thể chọn chính mình làm công việc cha.",
                    ErrorType.Validation));
            }

            var parentTask = await _taskItemRepository.GetByIdAsync(parentTaskId.Value, cancellationToken);
            if (parentTask is null || parentTask.IsDeleted || parentTask.ProjectId != project.Id)
            {
                return Result.Failure(new Error(
                    "Task.InvalidParent",
                    "Công việc cha không tồn tại hoặc không thuộc cùng dự án.",
                    ErrorType.Validation));
            }

            // Kiểm tra vòng lặp cha - con khi đã có currentTaskId
            if (currentTaskId.HasValue)
            {
                var visited = new HashSet<Guid> { currentTaskId.Value };
                var cursor = parentTask;
                while (cursor is not null)
                {
                    if (!visited.Add(cursor.Id))
                    {
                        return Result.Failure(new Error(
                            "Task.ParentCycle",
                            "Không thể thiết lập quan hệ cha - con vì tạo thành vòng lặp.",
                            ErrorType.Validation));
                    }

                    cursor = cursor.ParentTaskId.HasValue
                        ? await _taskItemRepository.GetByIdAsync(cursor.ParentTaskId.Value, cancellationToken)
                        : null;
                }
            }

            if (dueDate.HasValue && parentTask.DueDate.HasValue && dueDate.Value.Date > parentTask.DueDate.Value.Date)
            {
                return Result.Failure(new Error(
                    "Task.SubtaskExceedsParentDueDate",
                    $"Hạn chót công việc con ({dueDate.Value:dd/MM/yyyy}) không được vượt quá hạn chót công việc cha '{parentTask.Title}' ({parentTask.DueDate.Value:dd/MM/yyyy}).",
                    ErrorType.Validation));
            }
        }

        // Nếu đang cập nhật một task có subtask, đảm bảo DueDate mới không sớm hơn DueDate của subtask
        if (currentTaskId.HasValue && dueDate.HasValue)
        {
            var subtasks = await _taskItemRepository.GetSubtasksAsync(currentTaskId.Value, cancellationToken);
            var violatingSubtask = subtasks.FirstOrDefault(s =>
                !s.IsDeleted && s.DueDate.HasValue && s.DueDate.Value.Date > dueDate.Value.Date);

            if (violatingSubtask is not null)
            {
                return Result.Failure(new Error(
                    "Task.ParentDueDateBeforeSubtask",
                    $"Hạn chót mới ({dueDate.Value:dd/MM/yyyy}) sớm hơn hạn chót công việc con '{violatingSubtask.Title}' ({violatingSubtask.DueDate!.Value:dd/MM/yyyy}).",
                    ErrorType.Validation));
            }
        }

        // 5. Ràng buộc phụ thuộc Finish-to-Start theo ngày khi cập nhật task
        if (currentTaskId.HasValue)
        {
            if (startDate.HasValue)
            {
                var predecessors = await _dependencyRepository.GetPredecessorsAsync(currentTaskId.Value, cancellationToken);
                foreach (var dep in predecessors)
                {
                    var predTask = await _taskItemRepository.GetByIdAsync(dep.PredecessorTaskId, cancellationToken);
                    if (predTask is not null && !predTask.IsDeleted && predTask.DueDate.HasValue &&
                        predTask.DueDate.Value.Date > startDate.Value.Date)
                    {
                        return Result.Failure(new Error(
                            "Task.DependencyDateConflict",
                            $"Ngày bắt đầu ({startDate.Value:dd/MM/yyyy}) không được sớm hơn hạn chót công việc tiền nhiệm '{predTask.Title}' ({predTask.DueDate.Value:dd/MM/yyyy}).",
                            ErrorType.Validation));
                    }
                }
            }

            if (dueDate.HasValue)
            {
                var successors = await _dependencyRepository.GetSuccessorsAsync(currentTaskId.Value, cancellationToken);
                foreach (var dep in successors)
                {
                    var succTask = await _taskItemRepository.GetByIdAsync(dep.SuccessorTaskId, cancellationToken);
                    if (succTask is not null && !succTask.IsDeleted && succTask.StartDate.HasValue &&
                        dueDate.Value.Date > succTask.StartDate.Value.Date)
                    {
                        return Result.Failure(new Error(
                            "Task.DependencyDateConflict",
                            $"Hạn chót ({dueDate.Value:dd/MM/yyyy}) không được muộn hơn ngày bắt đầu công việc kế nhiệm '{succTask.Title}' ({succTask.StartDate.Value:dd/MM/yyyy}).",
                            ErrorType.Validation));
                    }
                }
            }
        }

        return Result.Success();
    }

    public Result ValidateDependencyDates(TaskItem predecessor, TaskItem successor)
    {
        if (predecessor.DueDate.HasValue &&
            successor.StartDate.HasValue &&
            predecessor.DueDate.Value.Date > successor.StartDate.Value.Date)
        {
            return Result.Failure(new Error(
                "Dependency.InvalidSchedule",
                $"Không thể tạo phụ thuộc Finish-to-Start vì hạn chót công việc tiền nhiệm '{predecessor.Title}' ({predecessor.DueDate.Value:dd/MM/yyyy}) muộn hơn ngày bắt đầu công việc kế nhiệm '{successor.Title}' ({successor.StartDate.Value:dd/MM/yyyy}).",
                ErrorType.Validation));
        }

        return Result.Success();
    }
}
