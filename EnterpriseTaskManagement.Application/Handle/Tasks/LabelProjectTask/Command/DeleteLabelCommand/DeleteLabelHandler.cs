using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Handle.Tasks.LabelProjectTask.Command.DeleteLabelCommand;

using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.LabelTask.Command.DeleteLabel;

public sealed class DeleteLabelHandler
    : IRequestHandler<DeleteLabelCommand, Result>
{
    private readonly ILabelRepository _labelRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser? _currentUser;
    private readonly IProjectAccessService? _projectAccessService;

    public DeleteLabelHandler(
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
        DeleteLabelCommand request,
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
                    "Chỉ Quản lý dự án hoặc Quản trị viên mới có quyền xóa nhãn dùng chung của dự án.",
                    ErrorType.Forbidden));
            }
        }

        label.SoftDelete(_currentUser?.UserId);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}