using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.HandlerEvents.Projects;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Domain.Services;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Project.Command.ChangeProjectManager;

[AuthorizePermission(PermissionConstants.Project.Update)]
public sealed record ChangeProjectManagerCommand(
    Guid ProjectId,
    Guid NewManagerId
) : IRequest<Result>;

public sealed class ChangeProjectManagerCommandHandler
    : IRequestHandler<ChangeProjectManagerCommand, Result>
{
    private readonly IProjectRepository _projectRepository;
    private readonly IUserRepository _userRepository;
    private readonly IEmployeeProfileRepository _employeeProfileRepository;
    private readonly IAuditTrail _audit;
    private readonly IActivityTrail _activity;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IPublisher _publisher;
    private readonly IProjectAccessService? _projectAccessService;

    public ChangeProjectManagerCommandHandler(
        IProjectRepository projectRepository,
        IUserRepository userRepository,
        IEmployeeProfileRepository employeeProfileRepository,
        IAuditTrail audit,
        IActivityTrail activity,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IPublisher publisher,
        IProjectAccessService? projectAccessService = null)
    {
        _projectRepository = projectRepository;
        _userRepository = userRepository;
        _employeeProfileRepository = employeeProfileRepository;
        _audit = audit;
        _activity = activity;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _publisher = publisher;
        _projectAccessService = projectAccessService;
    }

    public async Task<Result> Handle(
        ChangeProjectManagerCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not Guid actorUserId || actorUserId == Guid.Empty)
            return Result.Failure(CommonErrors.Unauthorized);

        if (request.ProjectId == Guid.Empty || request.NewManagerId == Guid.Empty)
            return Result.Failure(CommonErrors.Validation);

        var project = await _projectRepository.GetByIdAsync(request.ProjectId, cancellationToken);
        if (project is null || project.IsDeleted)
            return Result.Failure(ProjectErrors.ProjectNotFound);

        var isDepartmentHead = !_currentUser.IsAdmin &&
            _projectAccessService is not null &&
            await _projectAccessService.IsDepartmentHeadAsync(actorUserId, project.DepartmentId, cancellationToken);

        if (!_currentUser.IsAdmin && !isDepartmentHead)
        {
            return Result.Failure(new Error(
                "Project.ChangeManagerRequiresAdmin",
                "Chỉ Quản trị viên hệ thống (Admin) hoặc Trưởng phòng chủ quản mới có quyền chuyển giao Quản lý dự án.",
                ErrorType.Forbidden));
        }

        var guardResult = ProjectGuard.EnsureAllowed(project, ProjectOperation.ManageMembers, isAdminOrManager: true);
        if (guardResult.IsFailure)
            return guardResult;

        // Cho phép truyền User.Id hoặc EmployeeProfile.Id và chuẩn hóa về User.Id
        var targetEmployee = await _employeeProfileRepository.GetByUserIdAsync(request.NewManagerId, cancellationToken)
            ?? await _employeeProfileRepository.GetByIdAsync(request.NewManagerId, cancellationToken);

        if (targetEmployee is null || !targetEmployee.IsActive || targetEmployee.UserId == Guid.Empty)
            return Result.Failure(ProjectErrors.ProjectMemberEmployeeNotFound);

        var resolvedNewManagerUserId = targetEmployee.UserId;
        var targetUser = await _userRepository.GetByIdAsync(resolvedNewManagerUserId, cancellationToken);
        if (targetUser is null)
            return Result.Failure(ProjectErrors.ProjectMemberUserNotFound);

        // Cho phép chuyển giao PM cho thành viên chính thức của dự án (kể cả liên phòng ban) hoặc nhân sự chính thức thuộc phòng ban chủ quản
        if (_projectAccessService is not null)
        {
            var isEligibleForProject = await _projectAccessService.IsEligibleProjectManagerForProjectAsync(
                project.Id,
                resolvedNewManagerUserId,
                cancellationToken);
            var isEligible = isEligibleForProject
                ?? await _projectAccessService.IsEligibleProjectManagerAsync(
                    resolvedNewManagerUserId,
                    project.DepartmentId,
                    cancellationToken);

            if (!isEligible)
            {
                return Result.Failure(new Error(
                    "Project.InvalidManager",
                    "Quản lý dự án mới không hợp lệ. Người được chọn phải là thành viên chính thức đang tham gia dự án (không phải Chỉ xem/Thực tập sinh) hoặc nhân sự chính thức thuộc phòng ban chủ quản.",
                    ErrorType.Validation));
            }
        }

        var oldManagerId = project.ManagerId;
        if (oldManagerId == resolvedNewManagerUserId)
            return Result.Success();

        var oldManagerProfile = oldManagerId != Guid.Empty
            ? await _employeeProfileRepository.GetByUserIdAsync(oldManagerId, cancellationToken)
              ?? await _employeeProfileRepository.GetByIdAsync(oldManagerId, cancellationToken)
            : null;
        var oldManagerName = oldManagerProfile?.FullName ?? oldManagerId.ToString();
        var newManagerName = targetEmployee.FullName;

        // 1. Giữ PM cũ làm thành viên thường (Developer) trong dự án
        if (oldManagerId != Guid.Empty)
        {
            var oldMember = await _projectRepository.GetMemberAsync(project.Id, oldManagerId, cancellationToken);
            if (oldMember is not null && oldMember.IsActive && oldMember.Role == ProjectMemberRole.ProjectManager)
            {
                oldMember.ChangeRole(ProjectMemberRole.Developer);
            }
        }

        // 2. Đảm bảo PM mới nằm trong ProjectMembers với vai trò ProjectManager
        bool notifyNewMemberAdded = false;
        var existingNewMember = await _projectRepository.GetMemberAsync(project.Id, resolvedNewManagerUserId, cancellationToken);
        if (existingNewMember is not null)
        {
            if (!existingNewMember.IsActive)
            {
                var restoreRes = existingNewMember.Restore();
                if (restoreRes.IsFailure)
                    return restoreRes;
                notifyNewMemberAdded = true;
            }
            existingNewMember.ChangeRole(ProjectMemberRole.ProjectManager);
        }
        else
        {
            var createdMember = ProjectMember.Create(project.Id, resolvedNewManagerUserId, ProjectMemberRole.ProjectManager);
            if (createdMember.IsFailure)
                return Result.Failure(createdMember.Error);

            await _projectRepository.AddMemberAsync(createdMember.Value!, cancellationToken);
            notifyNewMemberAdded = true;
        }

        // 3. Cập nhật ManagerId của dự án
        var changeResult = project.ChangeManager(resolvedNewManagerUserId);
        if (changeResult.IsFailure)
            return changeResult;

        await _audit.RecordAsync(
            AuditModule.ProjectManagement,
            AuditEntityType.Project,
            project.Id,
            AuditAction.Update,
            $"Chuyển giao Quản lý dự án '{project.Name}': {oldManagerName} -> {newManagerName}.",
            oldValues: new { ManagerId = oldManagerId, ManagerName = oldManagerName },
            newValues: new { ManagerId = resolvedNewManagerUserId, ManagerName = newManagerName },
            cancellationToken: cancellationToken);

        await _activity.RecordAsync(
            ActivityType.ProjectUpdated,
            project.Id,
            $"Đã chuyển Quản lý dự án từ '{oldManagerName}' sang '{newManagerName}'",
            cancellationToken: cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (notifyNewMemberAdded && resolvedNewManagerUserId != actorUserId)
        {
            await _publisher.Publish(
                new ProjectMemberAddedEvent(
                    project.Id,
                    resolvedNewManagerUserId,
                    actorUserId,
                    project.Name),
                cancellationToken);
        }

        await _publisher.Publish(
            new ProjectUpdatedEvent(
                project.Id,
                actorUserId,
                project.Name,
                new[] { new FieldChange("Quản lý dự án", oldManagerName, newManagerName) }),
            cancellationToken);

        return Result.Success();
    }
}
