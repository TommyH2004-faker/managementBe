

using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Command.DeleteCheckListItem;
public sealed class DeleteChecklistItemHandler
    : IRequestHandler<DeleteChecklistItemCommand, Result>
{
    private readonly IChecklistItemRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteChecklistItemHandler(
        IChecklistItemRepository repository,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        DeleteChecklistItemCommand request,
        CancellationToken cancellationToken)
    {
        var item = await _repository.GetByIdAsync(
            request.Id,
            cancellationToken);

        if (item is null)
            return Result.Failure(CommonErrors.NotFound);

        var result = item.Delete();

        if (result.IsFailure)
            return result;

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}