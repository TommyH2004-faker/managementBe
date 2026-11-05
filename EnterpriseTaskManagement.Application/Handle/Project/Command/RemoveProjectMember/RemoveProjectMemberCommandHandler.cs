using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.HandlerEvents.Projects;
using EnterpriseTaskManagement.Application.Handle.Project.Command.AddProjectMember;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Project.Command.RemoveProjectMember;

public sealed class RemoveProjectMemberCommandHandler
    : IRequestHandler<RemoveProjectMemberCommand, Result>
{
    private readonly IProjectRepository _projectRepository;
    private readonly IAuditTrail _audit;
    private readonly IActivityTrail _activity;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IPublisher _publisher;

    public RemoveProjectMemberCommandHandler(
        IProjectRepository projectRepository,
        IAuditTrail audit,
        IActivityTrail activity,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IPublisher publisher)
    {
        _projectRepository = projectRepository;
        _audit = audit;
        _activity = activity;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _publisher = publisher;
    }

    public async Task<Result> Handle(
        RemoveProjectMemberCommand request,
        CancellationToken cancellationToken)
    {
        // ============================================================
        // 1. Check Project
        // ============================================================

        var projectExists =
            await _projectRepository.ExistsAsync(
                request.ProjectId,
                cancellationToken);

        if (!projectExists)
        {
            return Result.Failure(
                ProjectErrors.ProjectNotFound);
        }

        var project = await _projectRepository.GetByIdAsync(
            request.ProjectId,
            cancellationToken);

        if (project is null)
            return Result.Failure(ProjectErrors.ProjectNotFound);

        // ============================================================
        // 2. Find ProjectMember
        // ============================================================

        var member =
            await _projectRepository.GetMemberAsync(
                request.ProjectId,
                request.UserId,
                cancellationToken);

        if (member is null)
        {
            return Result.Failure(
                ProjectErrors.ProjectMemberNotFound);
        }

        // ============================================================
        // 3. Already removed
        // ============================================================

        if (!member.IsActive)
        {
            return Result.Failure(
                ProjectErrors.ProjectMemberAlreadyRemoved);
        }

        // ============================================================
        // 4. Soft remove
        // ============================================================

        var removeResult = member.Remove();

        if (removeResult.IsFailure)
        {
            return Result.Failure(
                removeResult.Error);
        }

        // ============================================================
        // 5. Save
        // ============================================================
        await _audit.RecordAsync(
        AuditModule.ProjectManagement, AuditEntityType.ProjectMember, request.ProjectId, AuditAction.RemoveMember,
        $"Gỡ thành viên {request.UserId} khỏi dự án.",
        oldValues: new { request.UserId },
        cancellationToken: cancellationToken);
        await _activity.RecordAsync(
            ActivityType.ProjectMemberChanged, request.ProjectId, "Đã gỡ một thành viên khỏi dự án",
            cancellationToken: cancellationToken);
        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        if (_currentUser.UserId is Guid removedBy)
        {
            await _publisher.Publish(
                new ProjectMemberRemovedEvent(
                    request.ProjectId,
                    request.UserId,
                    removedBy,
                    project.Name),
                cancellationToken);
        }

        return Result.Success();
    }
}