using EnterpriseTaskManagement.Domain.Common.Results;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Projects.Commands.ChangeProjectStatus;

/// <summary>
/// Action: "start" | "complete" | "cancel" | "onhold" | "resume" | "activate" | "deactivate"
/// </summary>
public sealed record ChangeProjectStatusCommand(
    Guid ProjectId,
    string Action) : IRequest<Result>;
