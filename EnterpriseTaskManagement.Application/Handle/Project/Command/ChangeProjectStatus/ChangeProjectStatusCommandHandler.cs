using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.ChangeProjectStatus;
using EnterpriseTaskManagement.Application.HandlerEvents.Projects;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Application.Handle.Project.Command.ChangeProjectStatus;

public sealed class ChangeProjectStatusCommandHandler : IRequestHandler<ChangeProjectStatusCommand, Result>
{
    private readonly IProjectRepository _projectRepository;
    private readonly IAuditTrail _audit;
    private readonly IActivityTrail _activity;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IPublisher _publisher;

    public ChangeProjectStatusCommandHandler(
        IProjectRepository projectRepository,
        IAuditTrail audit,
        IActivityTrail activity,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IPublisher publisher)
    {
        _projectRepository = projectRepository;
        _unitOfWork = unitOfWork;
        _audit = audit;
        _activity = activity;
        _currentUser = currentUser;
        _publisher = publisher;
    }

    public async Task<Result> Handle(
        ChangeProjectStatusCommand request,
        CancellationToken cancellationToken)
    {
        var project = await _projectRepository.GetByIdAsync(
            request.ProjectId,
            cancellationToken);

        if (project is null)
        {
            return Result.Failure(ProjectErrors.ProjectNotFound);
        }

        var action = request.Action.Trim().ToLowerInvariant();
        if (action == "reopen" && !_currentUser.IsAdmin)
            return Result.Failure(ProjectErrors.ReopenRequiresAdmin);

        var oldStatus = project.Status;
        var result = action switch
        {
            "start"      => project.Start(_currentUser.UserId),
            "complete"   => project.Complete(_currentUser.UserId),
            "cancel"     => project.Cancel(request.Reason, _currentUser.UserId),
            "onhold"     => project.PutOnHold(request.Reason, _currentUser.UserId),
            "resume"     => project.Resume(_currentUser.UserId),
            "reopen"     => project.Reopen(_currentUser.UserId),
            "activate"   => project.Status == ProjectStatus.OnHold ? project.Resume(_currentUser.UserId) : project.Start(_currentUser.UserId),
            "deactivate" => project.PutOnHold(request.Reason ?? "Dự án tạm ngưng hoạt động.", _currentUser.UserId),
            _ => Result.Failure(ProjectErrors.InvalidProjectAction)
        };

        if (result.IsFailure)
            return result;
        await _audit.RecordAsync(
        AuditModule.ProjectManagement, AuditEntityType.Project, project.Id, AuditAction.ChangeStatus,
        $"Đổi trạng thái dự án '{project.Name}': {oldStatus} -> {project.Status}.",
        newValues: new { request.Action, request.Reason, FromStatus = oldStatus, ToStatus = project.Status },
        cancellationToken: cancellationToken);
        await _activity.RecordAsync(
        ActivityType.ProjectStatusChanged, project.Id, $"Dự án '{project.Name}': {request.Action}",
        cancellationToken: cancellationToken);
        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Failure(new Error(
                "Project.ConcurrencyConflict",
                "Dự án đã được thay đổi hoặc xóa bởi thao tác khác. Vui lòng tải lại trang rồi thử lại.",
                ErrorType.Conflict));
        }

        if (_currentUser.UserId is Guid actorUserId &&
            oldStatus != project.Status)
        {
            await _publisher.Publish(
                new ProjectStatusChangedEvent(
                    project.Id,
                    actorUserId,
                    project.Name,
                    oldStatus.ToString(),
                    project.Status.ToString()),
                cancellationToken);
        }

        return Result.Success();
    }
}
