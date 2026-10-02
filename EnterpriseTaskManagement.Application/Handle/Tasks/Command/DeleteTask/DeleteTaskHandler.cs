using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.DeleteTask;

public sealed class DeleteTaskCommandHandler
    : IRequestHandler<DeleteTaskCommand, Result>
{
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly IUnitOfWork _unitOfWork;
    public DeleteTaskCommandHandler(
        ITaskItemRepository taskItemRepository , IUnitOfWork unitOfWork)
    {
        _taskItemRepository = taskItemRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        DeleteTaskCommand request,
        CancellationToken cancellationToken)
    {
        var task = await _taskItemRepository.GetByIdAsync(
            request.TaskId,
            cancellationToken);

        if (task is null)
        {
            return Result.Failure(
                CommonErrors.NotFound);
        }

        var deleteResult = task.Delete(null);

        if (deleteResult.IsFailure)
        {
            return deleteResult;
        }

        await _taskItemRepository.DeleteAsync(
            task,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);
        return Result.Success();
    }
}