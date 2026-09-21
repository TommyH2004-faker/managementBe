using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;
namespace EnterpriseTaskManagement.Application.Handle.kanbans.Command;
public record CreateBoardTaskCommand(
    Guid ProjectId,
    Guid BoardId,
    Guid ColumnId,
    string Title,
    string Description,
    DateTime? DueDate,
    int Priority) : IRequest<Result<KanbanBoardTaskResponse>>;