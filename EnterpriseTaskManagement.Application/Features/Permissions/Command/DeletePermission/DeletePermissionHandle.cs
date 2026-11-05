using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Features.Permissions.Command.DeletePermission;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

public class DeletePermissionHandle : IRequestHandler<DeletePermissionCommand, Result>
{
    private readonly IPermissionRepository _permissionRepository;
    private readonly IAuditTrail _audit;
    private readonly IUnitOfWork _unitOfWork;

    public DeletePermissionHandle(IPermissionRepository permissionRepository, IUnitOfWork unitOfWork, IAuditTrail audit)
    {
        _permissionRepository = permissionRepository;
        _unitOfWork = unitOfWork;
        _audit = audit;
    }

    public async Task<Result> Handle(DeletePermissionCommand request, CancellationToken cancellationToken)
    {
        var permission = await _permissionRepository.GetByIdAsync(request.Id, cancellationToken);
        if (permission == null)
        {
            return Result.Failure(PermissionErrors.NotFound);
        }
        await _audit.RecordAsync(
        AuditModule.Security, AuditEntityType.Permission, permission.Id, AuditAction.Delete,
        $"Xoá permission '{permission.DisplayName}'.",
        oldValues: new { permission.Id, permission.Module, permission.Action, permission.DisplayName },
        cancellationToken: cancellationToken);
        await _permissionRepository.DeleteAsync(permission.Id, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}