
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common.Settings;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.UpdateProject;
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
using Microsoft.Extensions.Options;

namespace EnterpriseTaskManagement.Application.Handle.Project.Command.UpdateProject;

public sealed class UpdateProjectCommandHandler
    : IRequestHandler<UpdateProjectCommand, Result>
{
    private readonly IProjectRepository _projectRepository;
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly ICurrentUser _currentUser;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditTrail _audit;
    private readonly IActivityTrail _activity;
    private readonly IPublisher _publisher;
    private readonly NotificationOptions _notificationOptions;

    public UpdateProjectCommandHandler(
        IProjectRepository projectRepository,
        ITaskItemRepository taskItemRepository,
        ICurrentUser currentUser,
        IAuditTrail audit,
        IActivityTrail activity,
        IUnitOfWork unitOfWork,
        IPublisher publisher,
        IOptions<NotificationOptions>? notificationOptions = null)
    {
        _projectRepository = projectRepository;
        _taskItemRepository = taskItemRepository;
        _currentUser = currentUser;
        _audit = audit;
        _activity = activity;
        _unitOfWork = unitOfWork;
        _publisher = publisher;
        _notificationOptions = notificationOptions?.Value ?? new NotificationOptions();
    }

    public async Task<Result> Handle(
        UpdateProjectCommand request,
        CancellationToken cancellationToken)
    {
        var project = await _projectRepository.GetByIdAsync(
            request.ProjectId,
            cancellationToken);

        if (project is null)
        {
            return Result.Failure(ProjectErrors.ProjectNotFound);
        }

        // Kiểm tra quyền hạn & trạng thái dự án qua ProjectGuard (Planning/Active/OnHold: Admin/PM; Completed/Cancelled: chặn)
        var currentUserId = _currentUser.UserId;
        bool isManager = currentUserId.HasValue && project.ManagerId == currentUserId.Value;
        bool isAdmin = _currentUser.IsAdmin;

        var guardResult = ProjectGuard.EnsureAllowed(project, ProjectOperation.UpdateProject, isAdmin || isManager);
        if (guardResult.IsFailure)
        {
            return guardResult;
        }

        // Kiểm tra chiều StartDate: nếu dời StartDate ra sau mà có task chưa xong có StartDate < ngày mới -> từ chối
        var tasksBeforeStartCount = await _taskItemRepository.CountTasksBeforeStartDateAsync(
            project.Id,
            request.StartDate,
            cancellationToken);

        if (tasksBeforeStartCount > 0)
        {
            return Result.Failure(new Error(
                "Project.TasksBeforeStartDate",
                $"Không thể dời ngày bắt đầu dự án sang {request.StartDate:dd/MM/yyyy} vì đang có {tasksBeforeStartCount} công việc chưa hoàn thành có ngày bắt đầu sớm hơn thời điểm này. Vui lòng điều chỉnh lịch các công việc trước.",
                ErrorType.Validation));
        }

        // Kiểm tra nếu rút ngắn ngày kết thúc dự án thì không được có task chưa hoàn thành vượt quá ngày mới
        if (request.EndDate.HasValue)
        {
            var exceedingTasksCount = await _taskItemRepository.CountTasksExceedingEndDateAsync(
                project.Id,
                request.EndDate.Value,
                cancellationToken);

            if (exceedingTasksCount > 0)
            {
                return Result.Failure(new Error(
                    "Project.TasksExceedEndDate",
                    $"Không thể rút ngắn ngày kết thúc dự án về {request.EndDate.Value:dd/MM/yyyy} do đang có {exceedingTasksCount} công việc chưa hoàn thành có hạn chót vượt quá thời điểm này. Vui lòng điều chỉnh hạn chót các công việc trước.",
                    ErrorType.Validation));
            }
        }

        // 1. Capture dữ liệu trước khi cập nhật.
        var oldValues = new
        {
            project.Name,
            project.Description,
            project.StartDate,
            project.EndDate,
            project.Priority,
            project.ManagerId
        };

        // 2. Thực hiện nghiệp vụ cập nhật.
        var updateResult = project.UpdateInformation(
            request.Name,
            request.Description,
            request.StartDate,
            request.EndDate,
            request.Priority);

        if (updateResult.IsFailure)
        {
            return updateResult;
        }

        // 2.1. Đổi Quản lý dự án (nếu được truyền vào) và tự động đảm bảo PM mới là ProjectMember (Role = ProjectManager)
        if (request.ManagerId.HasValue && request.ManagerId.Value != Guid.Empty && request.ManagerId.Value != project.ManagerId)
        {
            var changeMgrResult = project.ChangeManager(request.ManagerId.Value);
            if (changeMgrResult.IsFailure)
                return changeMgrResult;

            var existingNewPmMember = await _projectRepository.GetMemberAsync(project.Id, request.ManagerId.Value, cancellationToken);
            if (existingNewPmMember is not null)
            {
                if (!existingNewPmMember.IsActive)
                    existingNewPmMember.Restore();
                existingNewPmMember.ChangeRole(ProjectMemberRole.ProjectManager);
            }
            else
            {
                var newMemberResult = ProjectMember.Create(project.Id, request.ManagerId.Value, ProjectMemberRole.ProjectManager);
                if (newMemberResult.IsFailure)
                    return Result.Failure(newMemberResult.Error);
                await _projectRepository.AddMemberAsync(newMemberResult.Value!, cancellationToken);
            }
        }

        // 3. Capture dữ liệu thực tế sau khi cập nhật.
        var newValues = new
        {
            project.Name,
            project.Description,
            project.StartDate,
            project.EndDate,
            project.Priority,
            project.ManagerId
        };

        // 4. Audit: ghi nhận chi tiết thay đổi dữ liệu.
        await _audit.RecordAsync(
            AuditModule.ProjectManagement,
            AuditEntityType.Project,
            project.Id,
            AuditAction.Update,
            $"Cập nhật dự án '{project.Name}'.",
            oldValues,
            newValues,
            cancellationToken: cancellationToken);

        // 5. Activity: ghi nhận hoạt động nghiệp vụ.
        await _activity.RecordAsync(
            ActivityType.ProjectUpdated,
            project.Id,
            $"Đã cập nhật dự án '{project.Name}'",
            cancellationToken: cancellationToken);

        // 6. Lưu thay đổi.
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // 7. Phát sự kiện PROJECT_UPDATED cho toàn bộ thành viên + PM (trừ actor)
        if (currentUserId.HasValue && currentUserId.Value != Guid.Empty)
        {
            var tz = _notificationOptions.DisplayTimeZone;
            var fieldChanges = new List<FieldChange>();
            if (!string.Equals(oldValues.Name, project.Name, StringComparison.Ordinal))
                fieldChanges.Add(new FieldChange("Tên dự án", oldValues.Name, project.Name));
            if (oldValues.StartDate.Date != project.StartDate.Date)
                fieldChanges.Add(new FieldChange("Ngày bắt đầu", NotificationTimeFormatter.FormatDate(oldValues.StartDate, tz), NotificationTimeFormatter.FormatDate(project.StartDate, tz)));
            if (oldValues.EndDate?.Date != project.EndDate?.Date)
                fieldChanges.Add(new FieldChange("Ngày kết thúc", NotificationTimeFormatter.FormatDate(oldValues.EndDate, tz), NotificationTimeFormatter.FormatDate(project.EndDate, tz)));
            if (oldValues.Priority != project.Priority)
                fieldChanges.Add(new FieldChange("Độ ưu tiên", oldValues.Priority.ToString(), project.Priority.ToString()));
            if (oldValues.ManagerId != project.ManagerId)
                fieldChanges.Add(new FieldChange("Quản lý dự án", oldValues.ManagerId.ToString(), project.ManagerId.ToString()));

            if (fieldChanges.Count > 0)
            {
                await _publisher.Publish(
                    new ProjectUpdatedEvent(project.Id, currentUserId.Value, project.Name, fieldChanges),
                    cancellationToken);
            }
        }

        return Result.Success();
    }
}
