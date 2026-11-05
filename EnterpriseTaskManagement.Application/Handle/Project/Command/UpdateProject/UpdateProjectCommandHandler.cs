
using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.UpdateProject;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Project.Command.UpdateProject;

public sealed class UpdateProjectCommandHandler
    : IRequestHandler<UpdateProjectCommand, Result>
{
    private readonly IProjectRepository _projectRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditTrail _audit;
    private readonly IActivityTrail _activity;

    public UpdateProjectCommandHandler(
        IProjectRepository projectRepository,
        IAuditTrail audit,
        IActivityTrail activity,
        IUnitOfWork unitOfWork)
    {
        _projectRepository = projectRepository;
        _audit = audit;
        _activity = activity;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        UpdateProjectCommand request,
        CancellationToken cancellationToken)
    {
        var project = await _projectRepository.GetByIdAsync(
            request.ProjectId,
            cancellationToken);

        if (project is null)
        {
            return Result.Failure(ProjectErrors.ProjectNotFound);
        }

        // 1. Capture dữ liệu trước khi cập nhật.
        var oldValues = new
        {
            project.Name,
            project.Description,
            project.StartDate,
            project.EndDate,
            project.Priority
        };

        // 2. Thực hiện nghiệp vụ cập nhật.
        var updateResult = project.UpdateInformation(
            request.Name,
            request.Description,
            request.StartDate,
            request.EndDate,
            request.Priority);

        if (updateResult.IsFailure)
        {
            return updateResult;
        }

        // 3. Capture dữ liệu thực tế sau khi cập nhật.
        var newValues = new
        {
            project.Name,
            project.Description,
            project.StartDate,
            project.EndDate,
            project.Priority
        };

        // 4. Audit: ghi nhận chi tiết thay đổi dữ liệu.
        await _audit.RecordAsync(
            AuditModule.ProjectManagement,
            AuditEntityType.Project,
            project.Id,
            AuditAction.Update,
            $"Cập nhật dự án '{project.Name}'.",
            oldValues,
            newValues,
            cancellationToken: cancellationToken);

        // 5. Activity: ghi nhận hoạt động nghiệp vụ.
        await _activity.RecordAsync(
            ActivityType.ProjectUpdated,
            project.Id,
            $"Đã cập nhật dự án '{project.Name}'",
            cancellationToken: cancellationToken);

        // 6. Lưu thay đổi.
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
