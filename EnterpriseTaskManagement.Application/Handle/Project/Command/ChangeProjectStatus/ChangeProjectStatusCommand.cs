using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Common.Authorization;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Projects.Commands.ChangeProjectStatus;

/// <summary>
/// Action: "start" | "complete" | "cancel" | "onhold" | "resume" | "activate" | "deactivate"
/// </summary>
[AuthorizePermission(PermissionConstants.Project.Close)]
public sealed record ChangeProjectStatusCommand(
    Guid ProjectId,
    string Action,
    string? Reason = null,
    bool Force = false) : IRequest<Result>;
