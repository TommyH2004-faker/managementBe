using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Features.Roles.Command.DeleteRole;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;
namespace EnterpriseTaskManagement.Application.Features.Roles.Command.DeleteRole;
public class DeleteRoleHandle : IRequestHandler<DeleteRoleCommand, Result>
{
    private readonly IRoleRepository _roleRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditTrail _audit;

    public DeleteRoleHandle(IUnitOfWork unitOfWork, IRoleRepository roleRepository, IAuditTrail audit)
    {
        _roleRepository = roleRepository;
        _unitOfWork = unitOfWork;
        _audit = audit;
    }

    public async Task<Result> Handle(DeleteRoleCommand request, CancellationToken cancellationToken)
    {
        var role = await _roleRepository.GetByIdAsync(request.RoleId, cancellationToken);

        if (role == null)
        {
            return Result.Failure(RoleErrors.NotFound);
        }

        if (role.IsSystem)
        {
            return Result.Failure(RoleErrors.CannotDeleteSystemRole);
        }

        if (role.UserRoles.Any())
        {
            return Result.Failure(RoleErrors.RoleInUse);
        }
        await _audit.RecordAsync(
        AuditModule.Security, AuditEntityType.Role, role.Id, AuditAction.Delete,
        $"Xoá role '{role.DisplayName}'.",
        oldValues: new { role.Id, Code = role.Code.Value, role.DisplayName, role.Description },
        cancellationToken: cancellationToken);
        await _roleRepository.DeleteAsync(role.Id, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}