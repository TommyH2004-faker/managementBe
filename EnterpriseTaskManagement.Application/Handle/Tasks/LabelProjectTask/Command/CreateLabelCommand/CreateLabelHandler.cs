using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Handle.Tasks.LabelProjectTask.Command.CreateLabelCommand;

using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.LabelTask.Command.CreateLabel;

public sealed class CreateLabelHandler
    : IRequestHandler<CreateLabelCommand, Result<Guid>>
{
    private readonly ILabelRepository _labelRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser? _currentUser;
    private readonly IProjectAccessService? _projectAccessService;

    public CreateLabelHandler(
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

    public async Task<Result<Guid>> Handle(
        CreateLabelCommand request,
        CancellationToken cancellationToken)
    {
        if (_currentUser is not null && _projectAccessService is not null)
        {
            if (_currentUser.UserId is not Guid currentUserId || currentUserId == Guid.Empty)
            {
                return Result.Failure<Guid>(CommonErrors.Unauthorized);
            }

            if (!_currentUser.IsAdmin)
            {
                var memberCheck = await _projectAccessService.EnsureMemberOrManagerAsync(
                    request.ProjectId,
                    currentUserId,
                    cancellationToken);
                if (memberCheck.IsFailure)
                {
                    return Result.Failure<Guid>(memberCheck.Error);
                }

                if (await _projectAccessService.IsViewerOnlyAsync(request.ProjectId, currentUserId, cancellationToken))
                {
                    return Result.Failure<Guid>(new Error(
                        "Label.ViewerForbidden",
                        "Thành viên có quyền Chỉ xem không thể tạo nhãn mới trong dự án.",
                        ErrorType.Forbidden));
                }
            }
        }

        var normalizedName = (request.Name ?? string.Empty).Trim();
        var labels =
            await _labelRepository.GetByProjectIdAsync(
                request.ProjectId,
                cancellationToken);

        var exists = labels.Any(x =>
            string.Equals(
                (x.Name ?? string.Empty).Trim(),
                normalizedName,
                StringComparison.OrdinalIgnoreCase));

        if (exists)
        {
            return Result.Failure<Guid>(new Error(
                "Label.DuplicateName",
                "Nhãn này đã tồn tại trong dự án.",
                ErrorType.Validation));
        }

        var result = Label.Create(
            request.ProjectId,
            normalizedName,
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