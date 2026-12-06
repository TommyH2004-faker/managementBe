
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.HandlerEvents.Projects;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Services;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Project.Command.AddProjectMember;

public sealed class AddProjectMemberCommandHandler
    : IRequestHandler<AddProjectMemberCommand, Result>
{
    private readonly IProjectRepository _projectRepository;
    private readonly IAuditTrail _audit;
    private readonly IActivityTrail _activity;
    private readonly IUserRepository _userRepository;
    private readonly IEmployeeProfileRepository _employeeProfileRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IPublisher _publisher;
    private readonly IProjectAccessService? _projectAccessService;

    public AddProjectMemberCommandHandler(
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
        AddProjectMemberCommand request,
        CancellationToken cancellationToken)
    {
        // 1. Kiểm tra dự án.
        var projectExists = await _projectRepository.ExistsAsync(
            request.ProjectId,
            cancellationToken);

        if (!projectExists)
        {
            return Result.Failure(ProjectErrors.ProjectNotFound);
        }

        var project = await _projectRepository.GetByIdAsync(
            request.ProjectId,
            cancellationToken);

        if (project is null || project.IsDeleted)
            return Result.Failure(ProjectErrors.ProjectNotFound);

        // 1.1. Kiểm tra quyền: Chỉ Admin hoặc Quản lý dự án (PM) mới được thêm thành viên
        if (_currentUser.UserId is not Guid currentUserId || currentUserId == Guid.Empty)
            return Result.Failure(CommonErrors.Unauthorized);

        bool isManager = project.ManagerId == currentUserId ||
            (_projectAccessService is not null &&
             await _projectAccessService.IsProjectManagerAsync(project.Id, currentUserId, cancellationToken));

        if (!_currentUser.IsAdmin && !isManager)
        {
            return Result.Failure(new Error(
                "ProjectMember.AddForbidden",
                "Chỉ Quản lý dự án, Trưởng phòng chủ quản hoặc Quản trị viên mới có quyền thêm thành viên vào dự án.",
                ErrorType.Forbidden));
        }

        var guardResult = ProjectGuard.EnsureAllowed(project, ProjectOperation.ManageMembers, isAdminOrManager: true);
        if (guardResult.IsFailure)
            return guardResult;

        // 2. Kiểm tra user.
        var user = await _userRepository.GetByIdAsync(
            request.UserId,
            cancellationToken);

        if (user is null)
        {
            return Result.Failure(ProjectErrors.ProjectMemberUserNotFound);
        }

        // 3. Kiểm tra hồ sơ nhân viên.
        var employee = await _employeeProfileRepository.GetByUserIdAsync(
            request.UserId,
            cancellationToken);

        if (employee is null)
        {
            return Result.Failure(
                ProjectErrors.ProjectMemberEmployeeNotFound);
        }

        // 4. Kiểm tra thành viên hiện có.
        var existingMember = await _projectRepository.GetMemberAsync(
            request.ProjectId,
            request.UserId,
            cancellationToken);

        if (existingMember is not null)
        {
            // Thành viên đang hoạt động: không thêm trùng.
            if (existingMember.IsActive)
            {
                return Result.Failure(
                    ProjectErrors.ProjectMemberAlreadyExists);
            }

            // Thành viên đã tồn tại nhưng không hoạt động: khôi phục.
            var restoreResult = existingMember.Restore();

            if (restoreResult.IsFailure)
            {
                return Result.Failure(restoreResult.Error);
            }

            await _audit.RecordAsync(
                AuditModule.ProjectManagement,
                AuditEntityType.ProjectMember,
                request.ProjectId,
                AuditAction.AddMember,
                $"Khôi phục thành viên '{user.FullName}' vào dự án.",
                oldValues: new
                {
                    ProjectId = request.ProjectId,
                    UserId = request.UserId,
                    IsActive = false
                },
                newValues: new
                {
                    ProjectId = request.ProjectId,
                    UserId = request.UserId,
                    IsActive = true
                },
                cancellationToken: cancellationToken);

            await _activity.RecordAsync(
                ActivityType.ProjectMemberChanged,
                request.ProjectId,
                $"Đã khôi phục thành viên '{user.FullName}' vào dự án.",
                cancellationToken: cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            if (_currentUser.UserId is Guid restoredBy)
            {
                await _publisher.Publish(
                    new ProjectMemberAddedEvent(
                        request.ProjectId,
                        request.UserId,
                        restoredBy,
                        project.Name),
                    cancellationToken);
            }

            return Result.Success();
        }

        // 5. Tạo thành viên mới.
        var memberResult = ProjectMember.Create(
            request.ProjectId,
            request.UserId);

        if (memberResult.IsFailure)
        {
            return Result.Failure(memberResult.Error);
        }

        await _projectRepository.AddMemberAsync(
            memberResult.Value,
            cancellationToken);

        // 6. Audit: ghi nhận thay đổi dữ liệu.
        await _audit.RecordAsync(
            AuditModule.ProjectManagement,
            AuditEntityType.ProjectMember,
            request.ProjectId,
            AuditAction.AddMember,
            $"Thêm thành viên '{user.FullName}' vào dự án.",
            oldValues: null,
            newValues: new
            {
                ProjectId = request.ProjectId,
                UserId = request.UserId,
                IsActive = true
            },
            cancellationToken: cancellationToken);

        // 7. Activity: ghi nhận hoạt động nghiệp vụ.
        await _activity.RecordAsync(
            ActivityType.ProjectMemberChanged,
            request.ProjectId,
            $"Đã thêm thành viên '{user.FullName}' vào dự án.",
            cancellationToken: cancellationToken);

        // 8. Lưu thay đổi.
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        if (_currentUser.UserId is Guid addedBy)
        {
            await _publisher.Publish(
                new ProjectMemberAddedEvent(
                    request.ProjectId,
                    request.UserId,
                    addedBy,
                    project.Name),
                cancellationToken);
        }

        return Result.Success();
    }
}
