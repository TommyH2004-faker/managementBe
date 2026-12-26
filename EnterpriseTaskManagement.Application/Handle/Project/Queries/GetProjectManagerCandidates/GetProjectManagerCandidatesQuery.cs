using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Project.Queries.GetProjectManagerCandidates;

[AuthorizePermission(PermissionConstants.Project.Update)]
public sealed record GetProjectManagerCandidatesQuery(Guid ProjectId)
    : IRequest<Result<IReadOnlyList<ProjectManagerCandidateDto>>>;

public sealed class GetProjectManagerCandidatesQueryHandler
    : IRequestHandler<GetProjectManagerCandidatesQuery, Result<IReadOnlyList<ProjectManagerCandidateDto>>>
{
    private readonly IProjectRepository _projectRepository;
    private readonly ICurrentUser _currentUser;
    private readonly IProjectAccessService _projectAccessService;

    public GetProjectManagerCandidatesQueryHandler(
        IProjectRepository projectRepository,
        ICurrentUser currentUser,
        IProjectAccessService projectAccessService)
    {
        _projectRepository = projectRepository;
        _currentUser = currentUser;
        _projectAccessService = projectAccessService;
    }

    public async Task<Result<IReadOnlyList<ProjectManagerCandidateDto>>> Handle(
        GetProjectManagerCandidatesQuery request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not Guid actorUserId || actorUserId == Guid.Empty)
            return Result.Failure<IReadOnlyList<ProjectManagerCandidateDto>>(CommonErrors.Unauthorized);

        if (request.ProjectId == Guid.Empty)
            return Result.Failure<IReadOnlyList<ProjectManagerCandidateDto>>(CommonErrors.Validation);

        var project = await _projectRepository.GetByIdAsync(request.ProjectId, cancellationToken);
        if (project is null || project.IsDeleted)
            return Result.Failure<IReadOnlyList<ProjectManagerCandidateDto>>(ProjectErrors.ProjectNotFound);

        var isDepartmentHead = !_currentUser.IsAdmin &&
            await _projectAccessService.IsDepartmentHeadAsync(actorUserId, project.DepartmentId, cancellationToken);

        if (!_currentUser.IsAdmin && !isDepartmentHead)
        {
            return Result.Failure<IReadOnlyList<ProjectManagerCandidateDto>>(new Error(
                "Project.ChangeManagerRequiresAdmin",
                "Chỉ Quản trị viên hệ thống hoặc Trưởng phòng chủ quản mới có quyền chuyển giao Quản lý dự án.",
                ErrorType.Forbidden));
        }

        var candidates = await _projectAccessService.GetEligibleProjectManagerCandidatesAsync(
            request.ProjectId,
            cancellationToken);

        return Result.Success(candidates);
    }
}
