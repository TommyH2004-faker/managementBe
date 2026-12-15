using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.IdentityEnum;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Security;

public sealed class TaskAssignmentGuard : ITaskAssignmentGuard
{
    private static readonly HashSet<string> AdminRoleCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "SUPER_ADMIN",
        "ADMINS",
        "ADMIN",
        "ADMINISTRATOR"
    };

    private readonly ApplicationDbContext _db;
    private readonly IProjectAccessService _projectAccessService;

    public TaskAssignmentGuard(
        ApplicationDbContext db,
        IProjectAccessService projectAccessService)
    {
        _db = db;
        _projectAccessService = projectAccessService;
    }

    public async Task<Result> ValidateAddAssigneesAsync(
        Guid projectId,
        Guid actorUserId,
        bool actorIsAdmin,
        IEnumerable<Guid> targetAssigneeIds,
        CancellationToken cancellationToken = default)
    {
        var addedIds = (targetAssigneeIds ?? Enumerable.Empty<Guid>())
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList();

        if (addedIds.Count == 0)
            return Result.Success();

        if (projectId == Guid.Empty || actorUserId == Guid.Empty)
            return Result.Failure(CommonErrors.Unauthorized);

        var project = await _db.Projects
            .AsNoTracking()
            .Where(p => p.Id == projectId && !p.IsDeleted)
            .Select(p => new { p.Id, p.ManagerId, p.DepartmentId })
            .FirstOrDefaultAsync(cancellationToken);

        if (project is null)
            return Result.Failure(ProjectErrors.ProjectNotFound);

        var actorIsManager = actorIsAdmin ||
                             await _projectAccessService.IsProjectManagerAsync(projectId, actorUserId, cancellationToken);

        if (!actorIsAdmin && !actorIsManager)
        {
            var memberCheck = await _projectAccessService.EnsureMemberOrManagerAsync(projectId, actorUserId, cancellationToken);
            if (memberCheck.IsFailure)
                return memberCheck;

            if (await _projectAccessService.IsViewerOnlyAsync(projectId, actorUserId, cancellationToken))
            {
                return Result.Failure(new Error(
                    "Task.ViewerCannotAssign",
                    "Thành viên có quyền Chỉ xem không thể phân công người thực hiện.",
                    ErrorType.Forbidden));
            }
        }

        var actorCandidateIds = await ResolveCandidateIdsAsync(actorUserId, cancellationToken);

        var activeMembers = await _db.ProjectMembers
            .AsNoTracking()
            .Include(pm => pm.User)
                .ThenInclude(u => u.EmployeeProfile)
            .Include(pm => pm.User)
                .ThenInclude(u => u.UserRoles)
                    .ThenInclude(ur => ur.Role)
            .Where(pm => pm.ProjectId == projectId && pm.IsActive)
            .ToListAsync(cancellationToken);

        foreach (var targetId in addedIds)
        {
            var matchedMember = activeMembers.FirstOrDefault(pm =>
                pm.EmployeeId == targetId ||
                (pm.User?.EmployeeProfile is not null &&
                 (pm.User.EmployeeProfile.Id == targetId || pm.User.EmployeeProfile.UserId == targetId)));

            var targetIsProjectManagerId = false;
            HashSet<Guid> targetCandidateIds;

            if (matchedMember is not null)
            {
                if (matchedMember.User is null ||
                    matchedMember.User.IsDeleted ||
                    matchedMember.User.Status != UserStatus.Active ||
                    matchedMember.User.EmployeeProfile is null ||
                    matchedMember.User.EmployeeProfile.IsDeleted ||
                    !matchedMember.User.EmployeeProfile.IsActive)
                {
                    return Result.Failure(new Error(
                        "Task.InactiveAssignee",
                        "Không thể giao công việc cho thành viên đã ngừng hoạt động.",
                        ErrorType.Validation));
                }

                targetCandidateIds = new HashSet<Guid>
                {
                    matchedMember.EmployeeId,
                    matchedMember.User.Id,
                    matchedMember.User.EmployeeProfile.Id
                };
            }
            else
            {
                // Cho phép trường hợp Project.ManagerId là PM nhưng chưa nằm trong ProjectMembers (nếu còn active)
                var managerCandidates = project.ManagerId != Guid.Empty
                    ? await ResolveCandidateIdsAsync(project.ManagerId, cancellationToken)
                    : new HashSet<Guid>();

                if (!managerCandidates.Contains(targetId))
                {
                    return Result.Failure(new Error(
                        "Task.InvalidAssignee",
                        "Người thực hiện được giao phải là thành viên đang hoạt động trong dự án.",
                        ErrorType.Validation));
                }

                var mgrUserActive = await _db.Users
                    .AsNoTracking()
                    .AnyAsync(u =>
                        managerCandidates.Contains(u.Id) &&
                        !u.IsDeleted &&
                        u.Status == UserStatus.Active,
                        cancellationToken);

                if (!mgrUserActive)
                {
                    return Result.Failure(new Error(
                        "Task.InactiveAssignee",
                        "Không thể giao công việc cho thành viên đã ngừng hoạt động.",
                        ErrorType.Validation));
                }

                targetIsProjectManagerId = true;
                targetCandidateIds = managerCandidates;
            }

            // Quy tắc 1: Không ai được giao việc cho Viewer
            var targetIsPm =
                targetIsProjectManagerId ||
                (matchedMember?.Role == ProjectMemberRole.ProjectManager) ||
                (project.ManagerId != Guid.Empty && targetCandidateIds.Contains(project.ManagerId));

            var targetPrimaryUserId = matchedMember?.User?.Id ?? project.ManagerId;
            var targetIsDeptHead = project.DepartmentId != Guid.Empty &&
                                   await _projectAccessService.IsDepartmentHeadAsync(
                                       targetPrimaryUserId,
                                       project.DepartmentId,
                                       cancellationToken);

            if (!targetIsPm && !targetIsDeptHead && matchedMember?.Role == ProjectMemberRole.Viewer)
            {
                return Result.Failure(new Error(
                    "Task.ViewerCannotBeAssigned",
                    "Không thể giao công việc cho thành viên có quyền Chỉ xem.",
                    ErrorType.Validation));
            }

            // Quy tắc 2 & 3: Nếu người thao tác là Employee (không phải Admin/PM/Trưởng phòng dự án)
            if (!actorIsAdmin && !actorIsManager)
            {
                var isSelf = targetCandidateIds.Any(id => actorCandidateIds.Contains(id));
                if (isSelf)
                {
                    continue;
                }

                var targetIsAdmin = matchedMember?.User?.UserRoles?.Any(ur =>
                    ur.Role?.Code is not null && AdminRoleCodes.Contains(ur.Role.Code.Value)) == true;

                if (targetIsPm || targetIsDeptHead || targetIsAdmin)
                {
                    return Result.Failure(new Error(
                        "Task.CannotAssignSupervisor",
                        "Nhân viên không có quyền giao công việc cho Quản lý dự án, Trưởng phòng hoặc Quản trị viên.",
                        ErrorType.Forbidden));
                }
            }
        }

        return Result.Success();
    }

    public async Task<Result> ValidateRemoveAssignmentsAsync(
        Guid projectId,
        Guid actorUserId,
        bool actorIsAdmin,
        IEnumerable<TaskAssignment> assignmentsToRemove,
        CancellationToken cancellationToken = default)
    {
        var removals = (assignmentsToRemove ?? Enumerable.Empty<TaskAssignment>()).ToList();
        if (removals.Count == 0)
            return Result.Success();

        if (projectId == Guid.Empty || actorUserId == Guid.Empty)
            return Result.Failure(CommonErrors.Unauthorized);

        if (actorIsAdmin ||
            await _projectAccessService.IsProjectManagerAsync(projectId, actorUserId, cancellationToken))
        {
            return Result.Success();
        }

        var memberCheck = await _projectAccessService.EnsureMemberOrManagerAsync(projectId, actorUserId, cancellationToken);
        if (memberCheck.IsFailure)
            return memberCheck;

        if (await _projectAccessService.IsViewerOnlyAsync(projectId, actorUserId, cancellationToken))
        {
            return Result.Failure(new Error(
                "Task.ViewerCannotAssign",
                "Thành viên có quyền Chỉ xem không thể thay đổi người thực hiện.",
                ErrorType.Forbidden));
        }

        var actorCandidateIds = await ResolveCandidateIdsAsync(actorUserId, cancellationToken);

        foreach (var assignment in removals)
        {
            var isSelf = actorCandidateIds.Contains(assignment.EmployeeId);
            var isAssignedByActor = assignment.AssignedBy != Guid.Empty &&
                                    actorCandidateIds.Contains(assignment.AssignedBy);

            if (!isSelf && !isAssignedByActor)
            {
                return Result.Failure(new Error(
                    "Task.CannotRemoveAssignee",
                    "Bạn chỉ có thể tự gỡ mình hoặc gỡ người do chính bạn đã thêm vào công việc.",
                    ErrorType.Forbidden));
            }
        }

        return Result.Success();
    }

    private async Task<HashSet<Guid>> ResolveCandidateIdsAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var candidateIds = new HashSet<Guid> { userId };
        var profile = await _db.EmployeeProfiles
            .AsNoTracking()
            .Where(e => !e.IsDeleted && (e.UserId == userId || e.Id == userId))
            .Select(e => new { e.Id, e.UserId })
            .FirstOrDefaultAsync(cancellationToken);

        if (profile is not null)
        {
            if (profile.Id != Guid.Empty) candidateIds.Add(profile.Id);
            if (profile.UserId != Guid.Empty) candidateIds.Add(profile.UserId);
        }

        return candidateIds;
    }
}
