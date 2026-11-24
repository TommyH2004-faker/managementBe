using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.KanbanEnum;
using TaskStatusEnum = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

namespace EnterpriseTaskManagement.Domain.Services;

/// <summary>
/// Nguồn chân lý duy nhất ánh xạ giữa Kanban ColumnType và TaskStatus.
/// Mọi cột không nằm trong 4 loại chuẩn (hoặc Custom) sẽ bị từ chối rõ ràng.
/// </summary>
public static class TaskStatusMapper
{
    public static Result<TaskStatusEnum> FromColumnType(ColumnType columnType)
    {
        return columnType switch
        {
            ColumnType.Todo       => Result.Success(TaskStatusEnum.Todo),
            ColumnType.InProgress => Result.Success(TaskStatusEnum.InProgress),
            ColumnType.Review     => Result.Success(TaskStatusEnum.Review),
            ColumnType.Done       => Result.Success(TaskStatusEnum.Done),
            _ => Result.Failure<TaskStatusEnum>(new Error(
                "Kanban.UnsupportedColumnType",
                $"Loại cột Kanban '{columnType}' chưa được hỗ trợ ánh xạ sang trạng thái công việc.",
                ErrorType.Validation))
        };
    }

    public static Result<ColumnType> ToColumnType(TaskStatusEnum status)
    {
        return status switch
        {
            TaskStatusEnum.Todo       => Result.Success(ColumnType.Todo),
            TaskStatusEnum.InProgress => Result.Success(ColumnType.InProgress),
            TaskStatusEnum.Review     => Result.Success(ColumnType.Review),
            TaskStatusEnum.Done       => Result.Success(ColumnType.Done),
            _ => Result.Failure<ColumnType>(new Error(
                "Kanban.UnsupportedTaskStatus",
                $"Trạng thái công việc '{status}' không ánh xạ được sang loại cột Kanban hợp lệ.",
                ErrorType.Validation))
        };
    }
}
