using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Command.CreateCheckList;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using MediatR;
namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Command.CreateCheckList;
public sealed class CreateChecklistHandler
    : IRequestHandler<CreateChecklistCommand, Result<Guid>>
{
    private readonly IChecklistRepository _checklistRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateChecklistHandler(
        IChecklistRepository checklistRepository,
        IUnitOfWork unitOfWork)
    {
        _checklistRepository = checklistRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> Handle(
        CreateChecklistCommand request,
        CancellationToken cancellationToken)
    {
        var result = Checklist.Create(
            request.TaskId,
            request.Title);

        if (result.IsFailure)
            return Result.Failure<Guid>(result.Error);

        var checklist = result.Value;

        await _checklistRepository.AddAsync(
            checklist,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success(checklist.Id);
    }
}