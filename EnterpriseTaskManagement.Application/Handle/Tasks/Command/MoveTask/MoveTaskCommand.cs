using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.MoveTask;

[AuthorizePermission(PermissionConstants.Task.Move)]
public sealed record MoveTaskCommand(
    Guid TaskId,
    Guid ColumnId,
    int Position,
    bool SuppressMovedNotification = false,
    bool SuppressAuditAndActivity = false,
    bool IsReviewDecisionTransition = false,
    uint? Version = null
) : IRequest<Result>;
