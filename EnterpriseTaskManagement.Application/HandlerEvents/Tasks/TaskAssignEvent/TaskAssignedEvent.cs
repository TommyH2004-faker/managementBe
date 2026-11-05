using MediatR;

namespace EnterpriseTaskManagement.Application.HandlerEvents.Tasks.TaskAssignEvent;

public sealed record TaskAssignedEvent(
    Guid TaskId,
    string TaskTitle,
    Guid AssignedByUserId,
    IReadOnlyCollection<Guid> AssigneeEmployeeIds,
    Guid? ProjectId = null,
    Guid? BoardId = null) : INotification;
