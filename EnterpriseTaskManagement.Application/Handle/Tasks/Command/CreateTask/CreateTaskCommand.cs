using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CreateTask;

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
    IReadOnlyCollection<Guid> LabelIds
) : IRequest<Result<TaskCard>>;