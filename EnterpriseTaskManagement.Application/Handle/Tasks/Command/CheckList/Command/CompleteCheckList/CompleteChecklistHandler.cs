using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Command.CompleteCheckList;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Command.CompleteCheckList;
public sealed class CompleteChecklistHandler
    : IRequestHandler<CompleteChecklistCommand, Result>
{
    private readonly IChecklistRepository _checklistRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CompleteChecklistHandler(
        IChecklistRepository checklistRepository,
        IUnitOfWork unitOfWork)
    {
        _checklistRepository = checklistRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        CompleteChecklistCommand request,
        CancellationToken cancellationToken)
    {
        var checklist = await _checklistRepository.GetByIdAsync(
            request.Id,
            cancellationToken);

        if (checklist is null)
            return Result.Failure(CommonErrors.NotFound);

        var result = checklist.Complete();

        if (result.IsFailure)
            return result;

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}