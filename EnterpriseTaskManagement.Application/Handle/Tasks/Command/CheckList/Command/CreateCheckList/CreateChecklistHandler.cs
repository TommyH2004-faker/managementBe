using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Command.CreateCheckList;

public sealed class CreateChecklistHandler
    : IRequestHandler<CreateChecklistCommand, Result<Guid>>
{
    private readonly IChecklistRepository _checklistRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditTrail _auditTrail;
    private readonly IActivityTrail _activityTrail;
    private readonly ITaskItemRepository? _taskRepository;
    private readonly ICurrentUser? _currentUser;

    public CreateChecklistHandler(
        IChecklistRepository checklistRepository,
        IUnitOfWork unitOfWork,
        IAuditTrail auditTrail,
        IActivityTrail activityTrail,
        ITaskItemRepository? taskRepository = null,
        ICurrentUser? currentUser = null)
    {
        _checklistRepository = checklistRepository;
        _unitOfWork = unitOfWork;
        _auditTrail = auditTrail;
        _activityTrail = activityTrail;
        _taskRepository = taskRepository;
        _currentUser = currentUser;
    }

    public async Task<Result<Guid>> Handle(
        CreateChecklistCommand request,
        CancellationToken cancellationToken)
    {
        var taskCheck = await ChecklistTaskGuard.EnsureTaskEditableAsync(
            _taskRepository,
            request.TaskId,
            cancellationToken);
        if (taskCheck.IsFailure)
        {
            return Result.Failure<Guid>(taskCheck.Error);
        }

        var result = Checklist.Create(
            request.TaskId,
            request.Title);

        if (result.IsFailure)
        {
            return Result.Failure<Guid>(result.Error);
        }

        var checklist = result.Value;

        await _checklistRepository.AddAsync(
            checklist,
            cancellationToken);

        var description =
            $"Created checklist '{request.Title}' for task {request.TaskId}.";

        await _auditTrail.RecordAsync(
            module: AuditModule.ProjectManagement,
            entityType: AuditEntityType.Task,
            entityId: request.TaskId,
            action: AuditAction.Create,
            description: description,
            newValues: new
            {
                ChecklistId = checklist.Id,
                TaskId = request.TaskId,
                Title = request.Title
            },
            cancellationToken: cancellationToken);

        await _activityTrail.RecordAsync(
            activityType: ActivityType.ChecklistChanged,
            entityId: request.TaskId,
            title: "Checklist created",
            description: description,
            cancellationToken: cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success(checklist.Id);
    }
}
