using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.MoveTask;

public sealed class MoveTaskCommandHandler
    : IRequestHandler<MoveTaskCommand, Result>
{
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly IUnitOfWork _unitOfWork;

    public MoveTaskCommandHandler(
        ITaskItemRepository taskItemRepository,
        IUnitOfWork unitOfWork)
    {
        _taskItemRepository = taskItemRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        MoveTaskCommand request,
        CancellationToken cancellationToken)
    {
        if (request.TaskId == Guid.Empty ||
            request.ColumnId == Guid.Empty ||
            request.Position < 0)
        {
            return Result.Failure(
                CommonErrors.Validation);
        }

        var task = await _taskItemRepository.ReorderAsync(
            request.ColumnId,
            request.TaskId,
            request.Position,
            cancellationToken);

        if (task is null)
        {
            return Result.Failure(
                CommonErrors.NotFound);
        }

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}