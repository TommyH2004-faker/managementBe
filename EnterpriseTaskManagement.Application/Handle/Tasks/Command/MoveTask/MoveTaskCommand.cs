using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.MoveTask;

public sealed record MoveTaskCommand(
    Guid TaskId,
    Guid ColumnId,
    int Position
) : IRequest<Result>;