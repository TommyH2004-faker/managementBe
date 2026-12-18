using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.DeleteProject;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Project.Command.DeleteProject;

public sealed class DeleteProjectCommandHandler : IRequestHandler<DeleteProjectCommand, Result>
{
    private readonly IProjectRepository _projectRepository;
    private readonly IAuditTrail _audit;
    private readonly IActivityTrail _activity;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUser _currentUser;
    private readonly IProjectAccessService? _projectAccessService;

    public DeleteProjectCommandHandler(
        IProjectRepository projectRepository,
        IAuditTrail audit,
        IActivityTrail activity,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IProjectAccessService? projectAccessService = null)
    {
        _projectRepository = projectRepository;
        _audit = audit;
        _activity = activity;
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _projectAccessService = projectAccessService;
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

        var currentUserId = _currentUser.UserId;
        bool isManager = currentUserId.HasValue &&
            (_projectAccessService is not null
                ? await _projectAccessService.IsProjectManagerAsync(project.Id, currentUserId.Value, cancellationToken)
                : project.ManagerId == currentUserId.Value);

        if (!_currentUser.IsAdmin &&
            currentUserId.HasValue &&
            _projectAccessService is not null &&
            await _projectAccessService.IsDepartmentDeputyHeadForProjectAsync(project.Id, currentUserId.Value, cancellationToken))
        {
            return Result.Failure(new Error(
                "Project.DeleteForbidden",
                "Phó phòng không có quyền xóa dự án.",
                ErrorType.Forbidden));
        }

        if (!_currentUser.IsAdmin && !isManager)
        {
            return Result.Failure(new Error(
                "Project.DeleteForbidden",
                "Chỉ Quản lý dự án, Trưởng phòng chủ quản hoặc Quản trị viên mới có quyền xóa dự án.",
                ErrorType.Forbidden));
        }

        if (project.Status == ProjectStatus.Completed)
        {
            return Result.Failure(new Error(
                "Project.CannotDeleteCompletedProject",
                "Không thể xóa dự án đã Hoàn thành. Nếu thực sự cần chuyển vào Thùng rác, vui lòng mở lại hoặc hủy dự án trước.",
                ErrorType.Validation));
        }

        var oldValues = new { project.Status, project.IsDeleted };
        project.SoftDelete(_currentUser.UserId);

        await _audit.RecordAsync(
            AuditModule.ProjectManagement, AuditEntityType.Project, project.Id, AuditAction.Delete,
            $"Đã xóa mềm dự án '{project.Name}'.",
            oldValues,
            new { project.Status, project.IsDeleted, project.DeletedAt },
            cancellationToken: cancellationToken);
        await _activity.RecordAsync(
            ActivityType.ProjectUpdated, project.Id, $"Đã xoá dự án '{project.Name}'",
            cancellationToken: cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
