using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Handle.Tasks.LabelProjectTask.Command.RemoveTaskLabelCommand;
using EnterpriseTaskManagement.Application.HandlerEvents.Tasks;

using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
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
    private readonly IPublisher _publisher;

    public RemoveTaskLabelHandler(
        ITaskLabelRepository repository,
        IActivityTrail activity,
        IUnitOfWork unitOfWork,
        ITaskItemRepository taskRepository,
        ILabelRepository labelRepository,
        ICurrentUser currentUser,
        IPublisher publisher)
    {
        _repository = repository;
        _activity = activity;
        _unitOfWork = unitOfWork;
        _taskRepository = taskRepository;
        _labelRepository = labelRepository;
        _currentUser = currentUser;
        _publisher = publisher;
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

        var result = taskLabel.Remove();

        if (result.IsFailure)
            return result;
        await _activity.RecordAsync(
    ActivityType.LabelChanged, request.TaskId, "Đã gỡ một nhãn",
    cancellationToken: cancellationToken);
        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        var task = await _taskRepository.GetByIdAsync(request.TaskId, cancellationToken);
        var label = await _labelRepository.GetByIdAsync(request.LabelId, cancellationToken);
        if (task is not null && label is not null && _currentUser.UserId is Guid actorUserId)
        {
            await _publisher.Publish(
                new TaskLabelChangedEvent(
                    task.Id,
                    task.ProjectId,
                    task.BoardId,
                    task.Title,
                    actorUserId,
                    label.Name,
                    true),
                cancellationToken);
        }

        return Result.Success();
    }
}