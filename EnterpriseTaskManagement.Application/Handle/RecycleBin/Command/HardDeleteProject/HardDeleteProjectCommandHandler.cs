using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.RecycleBin.Command.HardDeleteProject;

public sealed record HardDeleteProjectCommand(Guid ProjectId) : IRequest<Result>;

public sealed class HardDeleteProjectCommandHandler : IRequestHandler<HardDeleteProjectCommand, Result>
{
    private readonly IRecycleBinRepository _recycleBinRepository;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditTrail _audit;
    private readonly IUnitOfWork? _unitOfWork;

    public HardDeleteProjectCommandHandler(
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

    public async Task<Result> Handle(HardDeleteProjectCommand request, CancellationToken cancellationToken)
    {
        if (!_currentUser.IsAdmin)
            return Result.Failure(CommonErrors.Forbidden);

        var project = await _recycleBinRepository.GetDeletedProjectByIdAsync(request.ProjectId, cancellationToken);
        if (project is null)
            return Result.Failure(CommonErrors.NotFound);

        await _recycleBinRepository.HardDeleteProjectAsync(project, cancellationToken);

        await _audit.RecordAsync(
            AuditModule.ProjectManagement,
            AuditEntityType.Project,
            project.Id,
            AuditAction.Delete,
            $"XÓA VĨNH VIỄN dự án '{project.Name}' và toàn bộ công việc liên quan khỏi hệ thống.",
            cancellationToken: cancellationToken);

        if (_unitOfWork is not null)
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return Result.Success();
    }
}
