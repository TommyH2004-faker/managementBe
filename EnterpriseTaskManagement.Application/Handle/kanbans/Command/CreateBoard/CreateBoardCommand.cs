
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Entities.Kanban;
using EnterpriseTaskManagement.Domain.Enums.KanbanEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.kanbans.Command.CreateBoard;

public sealed record CreateBoardCommand(
    Guid ProjectId,
    string Name,
    string? Description
 
) : IRequest<Result<KanbanBoardSummaryDto>>;

