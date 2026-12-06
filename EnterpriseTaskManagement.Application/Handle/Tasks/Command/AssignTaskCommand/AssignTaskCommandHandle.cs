
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks.TaskAssignEvent;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Services;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.AssignTaskCommand;

public sealed class AssignTaskCommandHandler
    : IRequestHandler<AssignTaskCommand, Result>
{
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly IProjectRepository _projectRepository;
    private readonly IAuditTrail _audit;
    private readonly IActivityTrail _activity;
    private readonly ITaskAssignmentRepository _taskAssignmentRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IPublisher _publisher;
    private readonly IProjectAccessService? _projectAccessService;

    public AssignTaskCommandHandler(
        ITaskItemRepository taskItemRepository,
        ITaskAssignmentRepository taskAssignmentRepository,
        IProjectRepository projectRepository,
        IAuditTrail audit,
        IActivityTrail activity,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IPublisher publisher,
        IProjectAccessService? projectAccessService = null)
    {
        _taskItemRepository = taskItemRepository;
        _taskAssignmentRepository = taskAssignmentRepository;
        _projectRepository = projectRepository;
        _audit = audit;
        _activity = activity;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _publisher = publisher;
        _projectAccessService = projectAccessService;
    }

    public async Task<Result> Handle(
        AssignTaskCommand request,
        CancellationToken cancellationToken)
    {
        // 1. Validate TaskId.
        if (request.TaskId == Guid.Empty)
        {
            return Result.Failure(CommonErrors.Validation);
        }

        // 2. Xác định người đang thực hiện thao tác.
        var assignedBy = _currentUser.UserId;

        if (!assignedBy.HasValue || assignedBy.Value == Guid.Empty)
        {
            return Result.Failure(CommonErrors.Unauthorized);
        }

        // 3. Kiểm tra task tồn tại.
        var task = await _taskItemRepository.GetByIdAsync(
            request.TaskId,
            cancellationToken);

        if (task is null)
        {
            return Result.Failure(CommonErrors.NotFound);
        }

        // 3.1. Kiểm tra dự án & quyền thao tác: Chỉ Admin, PM, hoặc Reporter mới được gán/đổi Assignee.
        var project = await _projectRepository.GetByIdAsync(
            task.ProjectId,
            cancellationToken);

        if (project is null)
        {
            return Result.Failure(CommonErrors.NotFound);
        }

        bool isManager = project.ManagerId == assignedBy.Value ||
                         (_projectAccessService is not null &&
                          await _projectAccessService.IsProjectManagerAsync(project.Id, assignedBy.Value, cancellationToken));
        bool isReporter = task.ReporterId == assignedBy.Value;
        bool isAdmin = _currentUser.IsAdmin;

        var guardResult = ProjectGuard.EnsureAllowed(project, ProjectOperation.ModifyTask, isAdmin || isManager);
        if (guardResult.IsFailure)
            return guardResult;

        if (!TaskFieldAuthorization.CanManageContentAndSchedule(isAdmin, isManager, isReporter))
        {
            return Result.Failure(new Error(
                "Task.AssigneeForbidden",
                "Chỉ Quản lý dự án, Người giao việc hoặc Quản trị viên mới có quyền phân công người thực hiện.",
                Domain.Enums.ErrorType.Forbidden));
        }

        // 4. Chuẩn hóa danh sách EmployeeId.
        var employeeIds = (request.EmployeeIds ?? Enumerable.Empty<Guid>())
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToHashSet();

        // 4.1. Kiểm tra hợp lệ: Các thành viên được gán phải thuộc dự án.
        if (employeeIds.Count > 0)
        {
            var projectMembers = await _projectRepository.GetMembersByProjectIdAsync(
                task.ProjectId,
                cancellationToken);

            var validMemberUserAndProfileIds = projectMembers
                .Select(m => m.EmployeeId)
                .Concat(projectMembers.Where(m => m.User?.EmployeeProfile != null).Select(m => m.User.EmployeeProfile.Id))
                .ToHashSet();

            if (project.ManagerId != Guid.Empty)
            {
                validMemberUserAndProfileIds.Add(project.ManagerId);
            }

            var invalidAssignees = employeeIds.Where(id => !validMemberUserAndProfileIds.Contains(id)).ToList();
            if (invalidAssignees.Count > 0)
            {
                return Result.Failure(new Error(
                    "Task.InvalidAssignee",
                    "Người thực hiện được gán phải là thành viên hợp lệ của dự án.",
                    Domain.Enums.ErrorType.Validation));
            }
        }

        // 5. Lấy toàn bộ assignment hiện có của task.
        var assignments = await _taskAssignmentRepository.GetByTaskIdAsync(
            request.TaskId,
            cancellationToken);

        var activeAssignments = assignments
            .Where(assignment => assignment.IsActive)
            .ToList();

        // Danh sách người thực hiện trước khi thay đổi.
        var oldAssigneeIds = activeAssignments
            .Select(assignment => assignment.EmployeeId)
            .ToHashSet();

        // Phân biệt ba loại thay đổi.
        var addedAssignees = new List<Guid>();
        var restoredAssignees = new List<Guid>();
        var removedAssignees = new List<Guid>();

        // 6. Gỡ những assignment đang hoạt động
        // nhưng không còn nằm trong danh sách yêu cầu.
        foreach (var assignment in activeAssignments)
        {
            if (employeeIds.Contains(assignment.EmployeeId))
            {
                continue;
            }

            var removeResult = assignment.Remove();

            if (removeResult.IsFailure)
            {
                return removeResult;
            }

            removedAssignees.Add(assignment.EmployeeId);
        }

        // 7. Tạo mới hoặc khôi phục assignment.
        foreach (var employeeId in employeeIds)
        {
            var existingAssignment = assignments
                .FirstOrDefault(assignment =>
                    assignment.EmployeeId == employeeId);

            // Chưa từng có assignment.
            if (existingAssignment is null)
            {
                var createResult = TaskAssignment.Create(
                    request.TaskId,
                    employeeId,
                    assignedBy.Value);

                if (createResult.IsFailure)
                {
                    return Result.Failure(createResult.Error);
                }

                await _taskAssignmentRepository.AddAsync(
                    createResult.Value,
                    cancellationToken);

                addedAssignees.Add(employeeId);

                continue;
            }

            // Đã có assignment nhưng đã bị gỡ trước đó.
            if (!existingAssignment.IsActive)
            {
                var restoreResult = existingAssignment.Restore();

                if (restoreResult.IsFailure)
                {
                    return restoreResult;
                }

                restoredAssignees.Add(employeeId);
            }
        }

        // 8. Chỉ ghi Audit và Activity khi có thay đổi thực tế.
        var hasChanges =
            addedAssignees.Count > 0 ||
            restoredAssignees.Count > 0 ||
            removedAssignees.Count > 0;

        if (hasChanges)
        {
            // Sắp xếp ID để dữ liệu log ổn định, dễ so sánh.
            var oldValues = new
            {
                Assignees = oldAssigneeIds
                    .OrderBy(id => id)
                    .ToArray()
            };

            var newValues = new
            {
                Assignees = employeeIds
                    .OrderBy(id => id)
                    .ToArray(),

                Added = addedAssignees
                    .OrderBy(id => id)
                    .ToArray(),

                Restored = restoredAssignees
                    .OrderBy(id => id)
                    .ToArray(),

                Removed = removedAssignees
                    .OrderBy(id => id)
                    .ToArray()
            };

            // 9. Audit: lưu lịch sử thay đổi người thực hiện.
            await _audit.RecordAsync(
                AuditModule.ProjectManagement,
                AuditEntityType.TaskAssignment,
                task.Id,
                AuditAction.Assign,
                $"Cập nhật người thực hiện task '{task.Title}': " +
                $"thêm mới {addedAssignees.Count}, " +
                $"khôi phục {restoredAssignees.Count}, " +
                $"gỡ {removedAssignees.Count}.",
                oldValues,
                newValues,
                cancellationToken: cancellationToken);

            // 10. Activity: ghi nhận hoạt động nghiệp vụ.
            await _activity.RecordAsync(
                ActivityType.TaskAssigned,
                task.Id,
                $"Đã cập nhật người thực hiện task '{task.Title}'.",
                $"Thêm mới {addedAssignees.Count} người, " +
                $"khôi phục {restoredAssignees.Count} người, " +
                $"gỡ {removedAssignees.Count} người.",
                cancellationToken);
        }

        // 11. Lưu thay đổi.
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var newlyAssigned = addedAssignees.Concat(restoredAssignees).Distinct().ToList();
        if (newlyAssigned.Count > 0)
        {
            await _publisher.Publish(
                new TaskAssignedEvent(task.Id, task.Title, assignedBy.Value, newlyAssigned, task.ProjectId, task.BoardId),
                cancellationToken);
        }

        if (removedAssignees.Count > 0)
        {
            await _publisher.Publish(
                new TaskUnassignedEvent(
                    task.Id,
                    task.ProjectId,
                    task.BoardId,
                    task.Title,
                    assignedBy.Value,
                    removedAssignees),
                cancellationToken);
        }

        return Result.Success();
    }
}
