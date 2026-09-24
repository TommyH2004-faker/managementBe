using EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Command.UpdateCheckList;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;
namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.CheckList.Command.UpdateCheckList;
public sealed class UpdateChecklistHandler
    : IRequestHandler<UpdateChecklistCommand, Result>
{
    private readonly IChecklistRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateChecklistHandler(
        IChecklistRepository repository,
        IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        UpdateChecklistCommand request,
        CancellationToken cancellationToken)
    {
        var checklist = await _repository.GetByIdAsync(
            request.Id,
            cancellationToken);

        if (checklist is null)
            return Result.Failure(CommonErrors.NotFound);

        var result = checklist.Rename(request.Title);

        if (result.IsFailure)
            return result;

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}