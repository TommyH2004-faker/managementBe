using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Authorization.Permissions.DTOs;
using EnterpriseTaskManagement.Application.Features.Permissions.Command.UpdatePermission;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;
namespace EnterpriseTaskManagement.Application.Features.Permissions.Command.UpdatePermission;
public class UpdatePermissionHandle : IRequestHandler<UpdatePermissionCommand, Result<PermissionResponse>>
{
    private readonly IPermissionRepository _permissionRepository;
    private readonly IAuditTrail _audit;
    private readonly IUnitOfWork _unitOfWork;

    public UpdatePermissionHandle(
        IPermissionRepository permissionRepository,
        IAuditTrail audit,
        IUnitOfWork unitOfWork)
    {
        _permissionRepository = permissionRepository;
        _unitOfWork = unitOfWork;
        _audit = audit;
    }

    public async Task<Result<PermissionResponse>> Handle(
        UpdatePermissionCommand request,
        CancellationToken cancellationToken)
    {
        var permission = await _permissionRepository.GetByIdAsync(request.Id, cancellationToken);

        if (permission is null)
        {
            return Result.Failure<PermissionResponse>(PermissionErrors.NotFound);
        }
        var oldValues = new { permission.Module, permission.Action, permission.DisplayName, permission.Description };
        permission.Update(
            request.Id,
            request.Module,
            request.Action,
            request.DisplayName,
            request.Description);
        await _audit.RecordAsync(
        AuditModule.Security, AuditEntityType.Permission, permission.Id, AuditAction.Update,
        $"Cập nhật permission '{permission.DisplayName}'.",
        oldValues,
        new { permission.Module, permission.Action, permission.DisplayName, permission.Description },
        cancellationToken: cancellationToken);
        await _permissionRepository.UpdateAsync(permission, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var response = new PermissionResponse(
            permission.Id,
            permission.Code,
            permission.Module,
            permission.Action,
            permission.DisplayName,
            permission.Description);

        return Result.Success(response);
    }
}