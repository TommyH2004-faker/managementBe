using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Common.Services;
using EnterpriseTaskManagement.Application.Handle.Tasks.LabelProjectTask.Command.RemoveTaskLabelCommand;

using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.LabelTask.Command.RemoveTaskLabel;

public sealed class RemoveTaskLabelHandler
    : IRequestHandler<RemoveTaskLabelCommand, Result>
{
    private readonly ITaskLabelRepository _repository;
    private readonly IActivityTrail _activity;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ITaskItemRepository _taskRepository;
    private readonly ILabelRepository _labelRepository;
    private readonly ICurrentUser _currentUser;
    private readonly IProjectAccessService? _projectAccessService;

    public RemoveTaskLabelHandler(
        ITaskLabelRepository repository,
        IActivityTrail activity,
        IUnitOfWork unitOfWork,
        ITaskItemRepository taskRepository,
        ILabelRepository labelRepository,
        ICurrentUser currentUser,
        IProjectAccessService? projectAccessService = null)
    {
        _repository = repository;
        _activity = activity;
        _unitOfWork = unitOfWork;
        _taskRepository = taskRepository;
        _labelRepository = labelRepository;
        _currentUser = currentUser;
        _projectAccessService = projectAccessService;
    }

    public async Task<Result> Handle(
        RemoveTaskLabelCommand request,
        CancellationToken cancellationToken)
    {
        var taskLabel =
            await _repository.GetByTaskAndLabelAsync(
                request.TaskId,
                request.LabelId,
                cancellationToken);

        if (taskLabel is null ||
            !taskLabel.IsActive)
        {
            return Result.Failure(
                CommonErrors.NotFound);
        }

        if (_projectAccessService is not null)
        {
            var task = await _taskRepository.GetByIdAsync(request.TaskId, cancellationToken);
            if (task is not null)
            {
                var permissions = await TaskPermissionGuard.EvaluateAsync(
                    task,
                    _currentUser,
                    _projectAccessService,
                    cancellationToken);

                if (permissions.IsViewerOnly)
                {
                    return Result.Failure(new Error(
                        "Label.ViewerForbidden",
                        "Thành viên có quyền Chỉ xem không thể gỡ nhãn khỏi công việc.",
                        ErrorType.Forbidden));
                }

                if (!permissions.CanExecuteTask)
                {
                    return Result.Failure(
                        TaskPermissionGuard.ExecuteTaskForbidden("gỡ nhãn khỏi công việc này"));
                }
            }
        }

        var result = taskLabel.Remove();

        if (result.IsFailure)
            return result;
        await _activity.RecordAsync(
    ActivityType.LabelChanged, request.TaskId, "Đã gỡ một nhãn",
    cancellationToken: cancellationToken);
        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}