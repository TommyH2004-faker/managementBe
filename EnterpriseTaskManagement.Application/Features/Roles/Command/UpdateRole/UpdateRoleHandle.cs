using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Common.ValueObjects;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Features.Roles.Command.UpdateRole;

public class UpdateRoleHandle
    : IRequestHandler<UpdateRoleCommand, Result>
{
    private readonly IRoleRepository _roleRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditTrail _audit;
    public UpdateRoleHandle(
        IRoleRepository roleRepository,
        IAuditTrail audit,
        IUnitOfWork unitOfWork)
    {
        _roleRepository = roleRepository;
        _audit = audit;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        UpdateRoleCommand request,
        CancellationToken cancellationToken)
    {
        var role = await _roleRepository.GetByIdAsync(
            request.Id,
            cancellationToken);

        if (role is null)
        {
            return Result.Failure(RoleErrors.NotFound);
        }

        if (role.IsSystem)
        {
            return Result.Failure(RoleErrors.CannotModifySystemRole);
        }

        // Convert string -> RoleCode
        var roleCodeResult = RoleCode.Create(request.Code);

        if (roleCodeResult.IsFailure)
        {
            return Result.Failure(roleCodeResult.Error);
        }

        if (EnterpriseTaskManagement.Domain.Entities.Identity.Role.SystemRoleCodes.Contains(roleCodeResult.Value.Value))
        {
            return Result.Failure(RoleErrors.CannotModifySystemRole);
        }
        var oldValues = new { Code = role.Code.Value, role.DisplayName, role.Description };
        var updateResult = role.Update(
            roleCodeResult.Value,
            request.DisplayName,
            request.Description
            
        );

        if (updateResult.IsFailure)
        {
            return updateResult;
        }
        await _audit.RecordAsync(
        AuditModule.Security, AuditEntityType.Role, role.Id, AuditAction.Update,
        $"Cập nhật role '{role.DisplayName}'.",
        oldValues,
        new { Code = role.Code.Value, role.DisplayName, role.Description },
        cancellationToken: cancellationToken);
        await _roleRepository.UpdateAsync(
            role,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}