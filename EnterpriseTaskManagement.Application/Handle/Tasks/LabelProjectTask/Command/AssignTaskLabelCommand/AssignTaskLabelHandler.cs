using EnterpriseTaskManagement.Application.Handle.Tasks.LabelProjectTask.Command.AssignTaskLabelCommand;

using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.LabelTask.Command.AssignTaskLabel;

public sealed class AssignTaskLabelHandler
    : IRequestHandler<
        AssignTaskLabelCommand,
        Result<Guid>>
{
    private readonly ITaskItemRepository _taskRepository;
    private readonly ILabelRepository _labelRepository;
    private readonly ITaskLabelRepository _taskLabelRepository;
    private readonly IUnitOfWork _unitOfWork;

    public AssignTaskLabelHandler(
        ITaskItemRepository taskRepository,
        ILabelRepository labelRepository,
        ITaskLabelRepository taskLabelRepository,
        IUnitOfWork unitOfWork)
    {
        _taskRepository = taskRepository;
        _labelRepository = labelRepository;
        _taskLabelRepository = taskLabelRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> Handle(
        AssignTaskLabelCommand request,
        CancellationToken cancellationToken)
    {
        var task =
            await _taskRepository.GetByIdAsync(
                request.TaskId,
                cancellationToken);

        if (task is null)
            return Result.Failure<Guid>(
                CommonErrors.NotFound);

        var label =
            await _labelRepository.GetByIdAsync(
                request.LabelId,
                cancellationToken);

        if (label is null || !label.IsActive)
            return Result.Failure<Guid>(
                CommonErrors.NotFound);

        if (label.ProjectId != task.ProjectId)
        {
            return Result.Failure<Guid>(
                CommonErrors.Validation);
        }

        var existing =
            await _taskLabelRepository.GetByTaskAndLabelAsync(
                request.TaskId,
                request.LabelId,
                cancellationToken);

        if (existing is not null)
        {
            if (existing.IsActive)
            {
                return Result.Success(existing.Id);
            }

            var restoreResult = existing.Restore();

            if (restoreResult.IsFailure)
                return Result.Failure<Guid>(
                    restoreResult.Error);

            await _unitOfWork.SaveChangesAsync(
                cancellationToken);

            return Result.Success(existing.Id);
        }

        var createResult =
            TaskLabel.Create(
                request.TaskId,
                request.LabelId);

        if (createResult.IsFailure)
            return Result.Failure<Guid>(
                createResult.Error);

        var taskLabel = createResult.Value;

        await _taskLabelRepository.AddAsync(
            taskLabel,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success(taskLabel.Id);
    }
}