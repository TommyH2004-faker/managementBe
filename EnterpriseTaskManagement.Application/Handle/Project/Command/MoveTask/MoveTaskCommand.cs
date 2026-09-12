using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Projects.Commands.MoveTask;

public sealed record MoveTaskCommand(
    Guid TaskId,
    Guid ColumnId,
    int Position) : IRequest<Result>;
