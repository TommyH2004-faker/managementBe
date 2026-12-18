using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.ChangeProjectStatus;
using EnterpriseTaskManagement.Application.HandlerEvents.Projects;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Application.Handle.Project.Command.ChangeProjectStatus;

public sealed class ChangeProjectStatusCommandHandler : IRequestHandler<ChangeProjectStatusCommand, Result>
{
    private readonly IProjectRepository _projectRepository;
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly IAuditTrail _audit;
    private readonly IActivityTrail _activity;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IPublisher _publisher;
    private readonly IProjectAccessService? _projectAccessService;

    public ChangeProjectStatusCommandHandler(
        IProjectRepository projectRepository,
        ITaskItemRepository taskItemRepository,
        IAuditTrail audit,
        IActivityTrail activity,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IPublisher publisher,
        IProjectAccessService? projectAccessService = null)
    {
        _projectRepository = projectRepository;
        _taskItemRepository = taskItemRepository;
        _unitOfWork = unitOfWork;
        _audit = audit;
        _activity = activity;
        _currentUser = currentUser;
        _publisher = publisher;
        _projectAccessService = projectAccessService;
    }

    public async Task<Result> Handle(
        ChangeProjectStatusCommand request,
        CancellationToken cancellationToken)
    {
        var project = await _projectRepository.GetByIdAsync(
            request.ProjectId,
            cancellationToken);

        if (project is null || project.IsDeleted)
        {
            return Result.Failure(ProjectErrors.ProjectNotFound);
        }

        var currentUserId = _currentUser.UserId;
        bool isAdmin = _currentUser.IsAdmin;
        // R2, R3, R5: Kiểm tra quyền tại thời điểm thao tác qua ProjectAccessService (không short-circuit theo project.ManagerId cũ)
        bool isManager = currentUserId.HasValue &&
            (_projectAccessService is not null
                ? await _projectAccessService.IsProjectManagerAsync(project.Id, currentUserId.Value, cancellationToken)
                : project.ManagerId == currentUserId.Value);

        var action = request.Action.Trim().ToLowerInvariant();
        if (action == "archive" &&
            !isAdmin &&
            currentUserId.HasValue &&
            _projectAccessService is not null &&
            await _projectAccessService.IsDepartmentDeputyHeadForProjectAsync(project.Id, currentUserId.Value, cancellationToken))
        {
            return Result.Failure(new Error(
                "Project.ArchiveForbidden",
                "Phó phòng không có quyền lưu trữ dự án.",
                ErrorType.Forbidden));
        }

        if (!isAdmin && !isManager)
        {
            return Result.Failure(new Error(
                "Project.StatusChangeForbidden",
                "Chỉ Quản lý dự án hợp lệ của phòng ban chủ quản, Trưởng phòng chủ quản hoặc Quản trị viên mới có quyền thay đổi trạng thái dự án.",
                ErrorType.Forbidden));
        }

        var oldStatus = project.Status;
        var incompleteTasksOnComplete = 0;

        if (action == "complete")
        {
            incompleteTasksOnComplete = await _taskItemRepository.CountIncompleteTasksAsync(
                project.Id,
                cancellationToken);

            if (incompleteTasksOnComplete > 0 && !request.Force)
            {
                return Result.Failure(new Error(
                    "Project.IncompleteTasksExist",
                    $"Còn {incompleteTasksOnComplete} công việc chưa hoàn thành trong dự án. Vui lòng hoàn tất toàn bộ công việc hoặc xác nhận vẫn hoàn thành dự án.",
                    ErrorType.Validation));
            }
        }

        var result = action switch
        {
            "start"      => project.Start(_currentUser.UserId),
            "planning" or "replan" => project.ReturnToPlanning(request.Reason, _currentUser.UserId),
            "complete"   => project.Complete(_currentUser.UserId),
            "cancel"     => project.Cancel(request.Reason, _currentUser.UserId),
            "onhold"     => project.PutOnHold(request.Reason, _currentUser.UserId),
            "resume"     => project.Resume(_currentUser.UserId),
            "reopen"     => project.Reopen(_currentUser.UserId),
            "activate"   => project.Status == ProjectStatus.OnHold ? project.Resume(_currentUser.UserId) : project.Start(_currentUser.UserId),
            "deactivate" => project.PutOnHold(request.Reason ?? "Dự án tạm ngưng hoạt động.", _currentUser.UserId),
            _ => Result.Failure(ProjectErrors.InvalidProjectAction)
        };

        if (result.IsFailure)
            return result;

        var activityDescription = action == "complete" && request.Force && incompleteTasksOnComplete > 0
            ? $"Bắt buộc hoàn thành dự án '{project.Name}' (force) khi còn {incompleteTasksOnComplete} công việc chưa hoàn thành"
            : $"Dự án '{project.Name}': {request.Action}";

        await _audit.RecordAsync(
            AuditModule.ProjectManagement, AuditEntityType.Project, project.Id, AuditAction.ChangeStatus,
            $"Đổi trạng thái dự án '{project.Name}': {oldStatus} -> {project.Status}." +
            (action == "complete" && request.Force && incompleteTasksOnComplete > 0
                ? $" (Force complete với {incompleteTasksOnComplete} công việc tồn đọng)"
                : string.Empty),
            newValues: new { request.Action, request.Reason, request.Force, IncompleteTasksCount = incompleteTasksOnComplete, FromStatus = oldStatus, ToStatus = project.Status },
            cancellationToken: cancellationToken);
        await _activity.RecordAsync(
            ActivityType.ProjectStatusChanged, project.Id, activityDescription,
            cancellationToken: cancellationToken);
        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Failure(new Error(
                "Project.ConcurrencyConflict",
                "Trạng thái dự án vừa thay đổi, vui lòng tải lại.",
                ErrorType.Conflict));
        }

        if (_currentUser.UserId is Guid actorUserId &&
            oldStatus != project.Status)
        {
            await _publisher.Publish(
                new ProjectStatusChangedEvent(
                    project.Id,
                    actorUserId,
                    project.Name,
                    oldStatus.ToString(),
                    project.Status.ToString()),
                cancellationToken);
        }

        return Result.Success();
    }
}
