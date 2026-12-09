using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.WorkLog.CreateWorkLog;

public sealed record CreateWorkLogCommand(
    Guid TaskId,
    DateTime StartTime,
    DateTime EndTime,
    string Description
) : IRequest<Result<Guid>>;

public sealed class CreateWorkLogCommandHandler : IRequestHandler<CreateWorkLogCommand, Result<Guid>>
{
    private readonly IWorkLogRepository _workLogRepository;
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly IProjectAccessService _projectAccessService;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditTrail _audit;
    private readonly IActivityTrail _activity;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IProjectRepository? _projectRepository;

    public CreateWorkLogCommandHandler(
        IWorkLogRepository workLogRepository,
        ITaskItemRepository taskItemRepository,
        IProjectAccessService projectAccessService,
        ICurrentUser currentUser,
        IAuditTrail audit,
        IActivityTrail activity,
        IUnitOfWork unitOfWork,
        IProjectRepository? projectRepository = null)
    {
        _workLogRepository = workLogRepository;
        _taskItemRepository = taskItemRepository;
        _projectAccessService = projectAccessService;
        _currentUser = currentUser;
        _audit = audit;
        _activity = activity;
        _unitOfWork = unitOfWork;
        _projectRepository = projectRepository;
    }

    public async Task<Result<Guid>> Handle(CreateWorkLogCommand request, CancellationToken cancellationToken)
    {
        var currentUserId = _currentUser.UserId;
        if (!currentUserId.HasValue || currentUserId.Value == Guid.Empty)
            return Result.Failure<Guid>(CommonErrors.Unauthorized);

        var task = await _taskItemRepository.GetByIdAsync(request.TaskId, cancellationToken);
        if (task is null || task.IsDeleted)
            return Result.Failure<Guid>(CommonErrors.NotFound);

        if (_projectRepository is not null)
        {
            var project = await _projectRepository.GetByIdAsync(task.ProjectId, cancellationToken);
            if (project is not null && project.Status != Domain.Enums.ProjectManagementEnum.ProjectStatus.Active)
            {
                return Result.Failure<Guid>(new Error(
                    "Project.WorkLogRequiresActive",
                    "Chỉ có thể ghi nhận giờ làm việc khi dự án đang ở trạng thái Đang hoạt động (Active).",
                    ErrorType.Validation));
            }
        }

        var memberCheck = await _projectAccessService.EnsureMemberOrManagerAsync(task.ProjectId, currentUserId.Value, cancellationToken);
        if (memberCheck.IsFailure)
            return Result.Failure<Guid>(memberCheck.Error);

        if (request.EndTime <= request.StartTime)
            return Result.Failure<Guid>(new Error("WorkLog.InvalidTime", "Thời gian kết thúc phải lớn hơn thời gian bắt đầu.", ErrorType.Validation));

        if (string.IsNullOrWhiteSpace(request.Description))
            return Result.Failure<Guid>(new Error("WorkLog.DescriptionRequired", "Nội dung công việc không được để trống.", ErrorType.Validation));

        var workLogResult = Domain.Entities.TaskManagement.WorkLog.Create(
            task.Id,
            currentUserId.Value,
            request.StartTime,
            request.EndTime,
            request.Description);

        if (workLogResult.IsFailure)
            return Result.Failure<Guid>(workLogResult.Error);

        var workLog = workLogResult.Value;
        await _workLogRepository.AddAsync(workLog, cancellationToken);

        await _audit.RecordAsync(
            AuditModule.ProjectManagement,
            AuditEntityType.Task,
            task.Id,
            AuditAction.Create,
            $"Ghi nhận {workLog.Hours} giờ làm việc cho task '{task.Title}'.",
            newValues: new { workLog.Id, workLog.Hours, workLog.StartTime, workLog.EndTime, workLog.Description },
            cancellationToken: cancellationToken);

        await _activity.RecordAsync(
            ActivityType.TaskUpdated,
            task.Id,
            $"Đã ghi nhận {workLog.Hours} giờ làm việc: {workLog.Description}",
            cancellationToken: cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(workLog.Id);
    }
}
