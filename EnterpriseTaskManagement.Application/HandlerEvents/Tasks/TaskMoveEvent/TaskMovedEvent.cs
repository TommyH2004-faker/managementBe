using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.HandlerEvents.Tasks.TaskMoveEvent;

public sealed record TaskMovedEvent(
    Guid TaskId,
    string TaskTitle,
    Domain.Enums.TaskManagementEnum.TaskStatus? OldStatus,
    Domain.Enums.TaskManagementEnum.TaskStatus? NewStatus,
    string ColumnName,
    Guid MovedByUserId,
    Guid? ProjectId = null,
    Guid? BoardId = null) : INotification;
