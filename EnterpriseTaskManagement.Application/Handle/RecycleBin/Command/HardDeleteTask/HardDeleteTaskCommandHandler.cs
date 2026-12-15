using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.RecycleBin.Command.HardDeleteTask;

public sealed record HardDeleteTaskCommand(Guid TaskId) : IRequest<Result>;

public sealed class HardDeleteTaskCommandHandler : IRequestHandler<HardDeleteTaskCommand, Result>
{
    private readonly IRecycleBinRepository _recycleBinRepository;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditTrail _audit;
    private readonly IUnitOfWork? _unitOfWork;

    public HardDeleteTaskCommandHandler(
        IRecycleBinRepository recycleBinRepository,
        ICurrentUser currentUser,
        IAuditTrail audit,
        IUnitOfWork? unitOfWork = null)
    {
        _recycleBinRepository = recycleBinRepository;
        _currentUser = currentUser;
        _audit = audit;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(HardDeleteTaskCommand request, CancellationToken cancellationToken)
    {
        var currentUserId = _currentUser.UserId;
        if (!currentUserId.HasValue || currentUserId.Value == Guid.Empty)
            return Result.Failure(CommonErrors.Unauthorized);

        var task = await _recycleBinRepository.GetDeletedTaskByIdAsync(request.TaskId, cancellationToken);
        if (task is null)
            return Result.Failure(CommonErrors.NotFound);

        var project = await _recycleBinRepository.GetDeletedProjectByIdAsync(task.ProjectId, cancellationToken);
        bool isAdmin = _currentUser.IsAdmin;
        bool isManager = project is not null && await _recycleBinRepository.CanUserManageProjectAsync(
            project,
            currentUserId.Value,
            cancellationToken);

        if (!isAdmin && !isManager)
            return Result.Failure(CommonErrors.Forbidden);

        await _recycleBinRepository.HardDeleteTaskAsync(task, cancellationToken);

        await _audit.RecordAsync(
            AuditModule.ProjectManagement,
            AuditEntityType.Task,
            task.Id,
            AuditAction.Delete,
            $"XÓA VĨNH VIỄN công việc '{task.Title}' khỏi hệ thống.",
            cancellationToken: cancellationToken);

        if (_unitOfWork is not null)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }
}
