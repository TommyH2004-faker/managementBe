using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.RecycleBin.Command.RestoreProject;

public sealed record RestoreProjectCommand(Guid ProjectId) : IRequest<Result>;

public sealed class RestoreProjectCommandHandler : IRequestHandler<RestoreProjectCommand, Result>
{
    private readonly IRecycleBinRepository _recycleBinRepository;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditTrail _audit;
    private readonly IActivityTrail _activity;

    public RestoreProjectCommandHandler(
        IRecycleBinRepository recycleBinRepository,
        ICurrentUser currentUser,
        IAuditTrail audit,
        IActivityTrail activity)
    {
        _recycleBinRepository = recycleBinRepository;
        _currentUser = currentUser;
        _audit = audit;
        _activity = activity;
    }

    public async Task<Result> Handle(RestoreProjectCommand request, CancellationToken cancellationToken)
    {
        var currentUserId = _currentUser.UserId;
        if (!currentUserId.HasValue || currentUserId.Value == Guid.Empty)
            return Result.Failure(CommonErrors.Unauthorized);

        var project = await _recycleBinRepository.GetDeletedProjectByIdAsync(request.ProjectId, cancellationToken);
        if (project is null)
            return Result.Failure(CommonErrors.NotFound);

        bool isAdmin = _currentUser.IsAdmin;
        bool isManager = project.ManagerId == currentUserId.Value;

        if (!isAdmin && !isManager)
            return Result.Failure(CommonErrors.Forbidden);

        await _recycleBinRepository.RestoreProjectAsync(project, cancellationToken);

        await _audit.RecordAsync(
            AuditModule.ProjectManagement,
            AuditEntityType.Project,
            project.Id,
            AuditAction.Update,
            $"Khôi phục dự án '{project.Name}' từ thùng rác.",
            cancellationToken: cancellationToken);

        await _activity.RecordAsync(
            ActivityType.ProjectUpdated,
            project.Id,
            $"Đã khôi phục dự án '{project.Name}' từ thùng rác",
            cancellationToken: cancellationToken);

        return Result.Success();
    }
}
