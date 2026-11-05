using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.DeleteProject;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Project.Command.DeleteProject;

public sealed class DeleteProjectCommandHandler : IRequestHandler<DeleteProjectCommand, Result>
{
    private readonly IProjectRepository _projectRepository;
    private readonly IAuditTrail _audit;
    private readonly IActivityTrail _activity;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;

    public DeleteProjectCommandHandler(
        IProjectRepository projectRepository,
        IAuditTrail audit,
        IActivityTrail activity,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser)
    {
        _projectRepository = projectRepository;
        _audit = audit;
        _activity = activity;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
    }

    public async Task<Result> Handle(
        DeleteProjectCommand request,
        CancellationToken cancellationToken)
    {
        var project = await _projectRepository.GetByIdAsync(
            request.ProjectId,
            cancellationToken);

        if (project is null)
        {
            return Result.Failure(ProjectErrors.ProjectNotFound);
        }

        if (project.Status is not (ProjectStatus.Planning or ProjectStatus.Cancelled))
            return Result.Failure(ProjectErrors.CannotDeleteActiveProject);

        var oldValues = new { project.Status, project.IsActive, project.IsDeleted };
        project.SoftDelete(_currentUser.UserId);

        await _audit.RecordAsync(
            AuditModule.ProjectManagement, AuditEntityType.Project, project.Id, AuditAction.Delete,
            $"Đã xóa mềm dự án '{project.Name}'.",
            oldValues,
            new { project.Status, project.IsActive, project.IsDeleted, project.DeletedAt },
            cancellationToken: cancellationToken);
        await _activity.RecordAsync(
            ActivityType.ProjectUpdated, project.Id, $"Đã xoá dự án '{project.Name}'",
            cancellationToken: cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
