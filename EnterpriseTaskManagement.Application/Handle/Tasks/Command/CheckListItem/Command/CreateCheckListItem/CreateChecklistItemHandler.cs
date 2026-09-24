using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using MediatR;
namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckListItem.Command.CreateCheckListItem;
public sealed class CreateChecklistItemHandler
    : IRequestHandler<CreateChecklistItemCommand, Result<Guid>>
{
    private readonly IChecklistItemRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateChecklistItemHandler(
        IChecklistItemRepository repository,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> Handle(
        CreateChecklistItemCommand request,
        CancellationToken cancellationToken)
    {
        var result = ChecklistItem.Create(
            request.ChecklistId,
            request.Content,
            request.OrderIndex);

        if (result.IsFailure)
            return Result.Failure<Guid>(result.Error);

        var item = result.Value;

        await _repository.AddAsync(
            item,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success(item.Id);
    }
}