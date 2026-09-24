using EnterpriseTaskManagement.Application.Handle.Tasks.LabelProjectTask.Command.UpdateLabelCommand;

using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.LabelTask.Command.UpdateLabel;

public sealed class UpdateLabelHandler
    : IRequestHandler<UpdateLabelCommand, Result>
{
    private readonly ILabelRepository _labelRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UpdateLabelHandler(
        ILabelRepository labelRepository,
        IUnitOfWork unitOfWork)
    {
        _labelRepository = labelRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        UpdateLabelCommand request,
        CancellationToken cancellationToken)
    {
        var label =
            await _labelRepository.GetByIdAsync(
                request.Id,
                cancellationToken);

        if (label is null)
            return Result.Failure(
                CommonErrors.NotFound);

        var renameResult =
            label.Rename(request.Name);

        if (renameResult.IsFailure)
            return renameResult;

        var colorResult =
            label.ChangeColor(request.Color);

        if (colorResult.IsFailure)
            return colorResult;

        var descriptionResult =
            label.UpdateDescription(
                request.Description);

        if (descriptionResult.IsFailure)
            return descriptionResult;

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}