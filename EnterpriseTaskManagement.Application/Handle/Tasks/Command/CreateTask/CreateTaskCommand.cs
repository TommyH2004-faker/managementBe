using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CreateTask;

[AuthorizePermission(PermissionConstants.Task.Create)]
public sealed record CreateTaskCommand(
    Guid ProjectId,
    Guid BoardId,
    Guid ColumnId,

    string Title,
    string Description,

    TaskType TaskType,
    TaskPriority Priority,

    DateTime? StartDate,
    DateTime? DueDate,

    int StoryPoint,
    decimal EstimateHour,

    IReadOnlyCollection<Guid> AssigneeIds,
    IReadOnlyCollection<Guid> LabelIds,
    Guid? ParentTaskId = null
) : IRequest<Result<TaskCard>>;