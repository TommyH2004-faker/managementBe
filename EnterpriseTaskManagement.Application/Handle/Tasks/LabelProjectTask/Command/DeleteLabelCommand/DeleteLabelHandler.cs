using EnterpriseTaskManagement.Application.Handle.Tasks.LabelProjectTask.Command.DeleteLabelCommand;

using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.LabelTask.Command.DeleteLabel;

public sealed class DeleteLabelHandler
    : IRequestHandler<DeleteLabelCommand, Result>
{
    private readonly ILabelRepository _labelRepository;
    private readonly IUnitOfWork _unitOfWork;

    public DeleteLabelHandler(
        ILabelRepository labelRepository,
        IUnitOfWork unitOfWork)
    {
        _labelRepository = labelRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        DeleteLabelCommand request,
        CancellationToken cancellationToken)
    {
        var label =
            await _labelRepository.GetByIdAsync(
                request.Id,
                cancellationToken);

        if (label is null)
            return Result.Failure(
                CommonErrors.NotFound);

        var result = label.Deactivate();

        if (result.IsFailure)
            return result;

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}