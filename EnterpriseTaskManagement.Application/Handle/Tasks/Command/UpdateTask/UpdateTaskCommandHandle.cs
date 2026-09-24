using EnterpriseTaskManagement.Application.Handle.Tasks.Command.UpdateTask;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;
namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.UpdateTask;
public sealed class UpdateTaskCommandHandler
    : IRequestHandler<UpdateTaskCommand, Result>
{
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateTaskCommandHandler(
        ITaskItemRepository taskItemRepository,
        IUnitOfWork unitOfWork)
    {
        _taskItemRepository = taskItemRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        UpdateTaskCommand request,
        CancellationToken cancellationToken)
    {
        if (request.TaskId == Guid.Empty)
            return Result.Failure(CommonErrors.Validation);

        var task = await _taskItemRepository.GetByIdAsync(
            request.TaskId,
            cancellationToken);

        if (task is null)
            return Result.Failure(CommonErrors.NotFound);

        var updateResult = task.Update(
            request.Title,
            request.Description);

        if (updateResult.IsFailure)
            return updateResult;

        var priorityResult = task.ChangePriority(
            request.Priority);

        if (priorityResult.IsFailure)
            return priorityResult;

        var scheduleResult = task.SetSchedule(
            request.StartDate,
            request.DueDate);

        if (scheduleResult.IsFailure)
            return scheduleResult;

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}