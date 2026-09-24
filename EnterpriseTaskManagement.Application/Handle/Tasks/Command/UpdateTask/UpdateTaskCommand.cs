using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using MediatR;
namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.UpdateTask;
public sealed record UpdateTaskCommand(
    Guid TaskId,
    string Title,
    string Description,
    TaskPriority Priority,
    DateTime? StartDate,
    DateTime? DueDate
) : IRequest<Result>;