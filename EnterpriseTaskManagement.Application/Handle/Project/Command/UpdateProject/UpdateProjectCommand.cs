using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Projects.Commands.UpdateProject;

public sealed record UpdateProjectCommand(
    Guid ProjectId,
    string Name,
    string Description,
    DateTime StartDate,
    DateTime? EndDate,
    ProjectPriority Priority) : IRequest<Result>;
