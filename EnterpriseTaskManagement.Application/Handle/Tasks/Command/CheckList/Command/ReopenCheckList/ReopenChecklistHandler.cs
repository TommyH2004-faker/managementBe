
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Command.ReopenCheckList;
public sealed class ReopenChecklistHandler
    : IRequestHandler<ReopenChecklistCommand, Result>
{
    private readonly IChecklistRepository _checklistRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ReopenChecklistHandler(
        IChecklistRepository checklistRepository,
        IUnitOfWork unitOfWork)
    {
        _checklistRepository = checklistRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        ReopenChecklistCommand request,
        CancellationToken cancellationToken)
    {
        var checklist = await _checklistRepository.GetByIdAsync(
            request.Id,
            cancellationToken);

        if (checklist is null)
            return Result.Failure(CommonErrors.NotFound);

        var result = checklist.Reopen();

        if (result.IsFailure)
            return result;

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}