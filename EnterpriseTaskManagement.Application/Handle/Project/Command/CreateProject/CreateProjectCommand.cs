using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Projects.Commands.CreateProject;

public sealed record CreateProjectCommand(
    string Code,
    string Name,
    string Description,
    Guid DepartmentId,
    Guid ManagerId,
    IReadOnlyCollection<Guid> MemberIds,
    DateTime StartDate,
    DateTime? EndDate,
    ProjectPriority Priority) : IRequest<Result<ProjectDetail>>;
