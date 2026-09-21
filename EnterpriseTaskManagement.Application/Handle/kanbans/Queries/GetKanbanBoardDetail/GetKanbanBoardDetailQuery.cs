using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;
namespace EnterpriseTaskManagement.Application.Handle.kanbans.Queries.GetKanbanBoardDetail;
public sealed record GetKanbanBoardDetailQuery(
    Guid ProjectId,
    Guid BoardId
) : IRequest<Result<BoardDetail>>;