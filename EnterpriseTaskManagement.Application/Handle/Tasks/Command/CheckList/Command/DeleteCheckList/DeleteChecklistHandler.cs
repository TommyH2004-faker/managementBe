using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Command.DeleteCheckList;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;
namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Command.DeleteCheckList;
public sealed class DeleteChecklistHandler
    : IRequestHandler<DeleteChecklistCommand, Result>
{
    private readonly IChecklistRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteChecklistHandler(
        IChecklistRepository repository,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        DeleteChecklistCommand request,
        CancellationToken cancellationToken)
    {
        var checklist = await _repository.GetByIdAsync(
            request.Id,
            cancellationToken);

        if (checklist is null)
            return Result.Failure(CommonErrors.NotFound);

        var result = checklist.Delete();

        if (result.IsFailure)
            return result;

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}