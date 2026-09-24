using EnterpriseTaskManagement.Application.Handle.Tasks.LabelProjectTask.Command.CreateLabelCommand;

using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.LabelTask.Command.CreateLabel;

public sealed class CreateLabelHandler
    : IRequestHandler<CreateLabelCommand, Result<Guid>>
{
    private readonly ILabelRepository _labelRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateLabelHandler(
        ILabelRepository labelRepository,
        IUnitOfWork unitOfWork)
    {
        _labelRepository = labelRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid>> Handle(
        CreateLabelCommand request,
        CancellationToken cancellationToken)
    {
        var labels =
            await _labelRepository.GetByProjectIdAsync(
                request.ProjectId,
                cancellationToken);

        var exists = labels.Any(x =>
            string.Equals(
                x.Name,
                request.Name.Trim(),
                StringComparison.OrdinalIgnoreCase));

        if (exists)
        {
            return Result.Failure<Guid>(
                CommonErrors.Validation);
        }

        var result = Label.Create(
            request.ProjectId,
            request.Name,
            request.Color,
            request.Description);

        if (result.IsFailure)
            return Result.Failure<Guid>(
                result.Error);

        var label = result.Value;

        await _labelRepository.AddAsync(
            label,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success(label.Id);
    }
}