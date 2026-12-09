using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.NotificationEnum;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Project.Command.RequestProjectActivation;

public sealed class RequestProjectActivationCommandHandler
    : IRequestHandler<RequestProjectActivationCommand, Result>
{
    private readonly IProjectRepository _projectRepository;
    private readonly IProjectAccessService _projectAccessService;
    private readonly INotificationRepository _notificationRepository;
    private readonly INotificationService _notificationService;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IActivityTrail _activity;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public RequestProjectActivationCommandHandler(
        IProjectRepository projectRepository,
        IProjectAccessService projectAccessService,
        INotificationRepository notificationRepository,
        INotificationService notificationService,
        IDepartmentRepository departmentRepository,
        IActivityTrail activity,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _projectRepository = projectRepository;
        _projectAccessService = projectAccessService;
        _notificationRepository = notificationRepository;
        _notificationService = notificationService;
        _departmentRepository = departmentRepository;
        _activity = activity;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<Result> Handle(
        RequestProjectActivationCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not Guid actorUserId || actorUserId == Guid.Empty)
        {
            return Result.Failure(CommonErrors.Unauthorized);
        }

        var project = await _projectRepository.GetByIdAsync(request.ProjectId, cancellationToken);
        if (project is null || project.IsDeleted)
        {
            return Result.Failure(ProjectErrors.ProjectNotFound);
        }

        var memberCheck = await _projectAccessService.EnsureMemberOrManagerAsync(
            project.Id,
            actorUserId,
            cancellationToken);
        if (memberCheck.IsFailure)
        {
            return memberCheck;
        }

        if (project.Status != ProjectStatus.Planning)
        {
            return Result.Failure(new Error(
                "Project.NotInPlanning",
                "Chỉ có thể gửi yêu cầu kích hoạt khi dự án đang ở trạng thái Đang lên kế hoạch (Planning).",
                ErrorType.Validation));
        }

        var cycleTicks = (project.StatusChangedAt ?? project.CreatedAt).Ticks;
        var dedupKey = $"project-activate-req:{project.Id}:{cycleTicks}";
        var alreadySent = await _notificationRepository.ExistsByDeduplicationKeyAsync(dedupKey, cancellationToken);
        if (!alreadySent && project.StatusChangedAt == null)
        {
            alreadySent = await _notificationRepository.ExistsByDeduplicationKeyAsync($"project-activate-req:{project.Id}", cancellationToken);
        }
        if (alreadySent)
        {
            return Result.Failure(new Error(
                "Project.ActivationAlreadyRequested",
                "Yêu cầu kích hoạt dự án này đã được gửi tới Quản lý dự án rồi (chỉ gửi 1 lần để tránh spam).",
                ErrorType.Conflict));
        }

        var recipientIds = new List<Guid>();
        if (project.ManagerId != Guid.Empty)
        {
            recipientIds.Add(project.ManagerId);
        }

        var department = await _departmentRepository.GetByIdAsync(project.DepartmentId, cancellationToken);
        if (department?.ManagerUserId is Guid deptManagerId && deptManagerId != Guid.Empty)
        {
            recipientIds.Add(deptManagerId);
        }

        var detail = await _projectRepository.GetDetailAsync(project.Id, cancellationToken);
        var plannedTaskCount = detail?.Boards?.Sum(b => b.TaskCount) ?? 0;

        var content = plannedTaskCount > 0
            ? $"Thành viên dự án thông báo dự án '{project.Name}' đã chuẩn bị {plannedTaskCount} công việc ở cột Cần làm và đề xuất Quản lý dự án kích hoạt để bắt đầu thực hiện."
            : $"Thành viên dự án đề xuất Quản lý dự án kích hoạt dự án '{project.Name}' sang trạng thái Đang hoạt động.";

        await _notificationService.SendToEmployeesAsync(
            title: "Đề xuất kích hoạt dự án",
            content: content,
            type: NotificationType.Project,
            priority: NotificationPriority.High,
            senderUserId: actorUserId,
            recipientEmployeeIds: recipientIds,
            projectId: project.Id,
            notificationCode: "PROJECT_ACTIVATION_REQUESTED",
            deduplicationKey: dedupKey,
            excludeSender: false,
            cancellationToken: cancellationToken);

        await _activity.RecordAsync(
            ActivityType.ProjectStatusChanged,
            project.Id,
            $"Thành viên đã gửi yêu cầu kích hoạt dự án '{project.Name}' tới Quản lý dự án",
            cancellationToken: cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
