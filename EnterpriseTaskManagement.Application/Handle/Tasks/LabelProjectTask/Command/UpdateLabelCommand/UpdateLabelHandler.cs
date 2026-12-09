using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Handle.Tasks.LabelProjectTask.Command.UpdateLabelCommand;

using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.LabelTask.Command.UpdateLabel;

public sealed class UpdateLabelHandler
    : IRequestHandler<UpdateLabelCommand, Result>
{
    private readonly ILabelRepository _labelRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser? _currentUser;
    private readonly IProjectAccessService? _projectAccessService;

    public UpdateLabelHandler(
        ILabelRepository labelRepository,
        IUnitOfWork unitOfWork,
        ICurrentUser? currentUser = null,
        IProjectAccessService? projectAccessService = null)
    {
        _labelRepository = labelRepository;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _projectAccessService = projectAccessService;
    }

    public async Task<Result> Handle(
        UpdateLabelCommand request,
        CancellationToken cancellationToken)
    {
        var label =
            await _labelRepository.GetByIdAsync(
                request.Id,
                cancellationToken);

        if (label is null || label.IsDeleted)
            return Result.Failure(
                CommonErrors.NotFound);

        if (_currentUser is not null && _projectAccessService is not null)
        {
            if (_currentUser.UserId is not Guid currentUserId || currentUserId == Guid.Empty)
                return Result.Failure(CommonErrors.Unauthorized);

            var isManager = await _projectAccessService.IsProjectManagerAsync(label.ProjectId, currentUserId, cancellationToken);
            if (!_currentUser.IsAdmin && !isManager)
            {
                return Result.Failure(new Error(
                    "Label.ManageForbidden",
                    "Chỉ Quản lý dự án hoặc Quản trị viên mới có quyền chỉnh sửa nhãn dùng chung của dự án.",
                    ErrorType.Forbidden));
            }
        }

        var normalizedName = (request.Name ?? string.Empty).Trim();
        var projectLabels = await _labelRepository.GetByProjectIdAsync(label.ProjectId, cancellationToken);
        var duplicateExists = projectLabels.Any(x =>
            x.Id != label.Id &&
            !x.IsDeleted &&
            string.Equals((x.Name ?? string.Empty).Trim(), normalizedName, StringComparison.OrdinalIgnoreCase));

        if (duplicateExists)
        {
            return Result.Failure(new Error(
                "Label.DuplicateName",
                "Nhãn này đã tồn tại trong dự án.",
                ErrorType.Validation));
        }

        var renameResult =
            label.Rename(normalizedName);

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