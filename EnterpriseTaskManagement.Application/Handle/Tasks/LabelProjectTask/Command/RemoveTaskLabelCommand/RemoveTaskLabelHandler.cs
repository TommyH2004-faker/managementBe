using EnterpriseTaskManagement.Application.Handle.Tasks.LabelProjectTask.Command.RemoveTaskLabelCommand;

using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.LabelTask.Command.RemoveTaskLabel;

public sealed class RemoveTaskLabelHandler
    : IRequestHandler<RemoveTaskLabelCommand, Result>
{
    private readonly ITaskLabelRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public RemoveTaskLabelHandler(
        ITaskLabelRepository repository,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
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

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}