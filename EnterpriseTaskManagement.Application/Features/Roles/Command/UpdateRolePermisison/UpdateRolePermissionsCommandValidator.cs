using EnterpriseTaskManagement.Application.Features.Roles.Command.UpdateRolePermisison;
using FluentValidation;
namespace EnterpriseTaskManagement.Application.Features.Roles.Command.UpdateRolePermisison;
public sealed class UpdateRolePermissionsCommandValidator
    : AbstractValidator<UpdateRolePermissionsCommand>
{
    public UpdateRolePermissionsCommandValidator()
    {
        RuleFor(x => x.RoleId)
            .NotEmpty();

        RuleFor(x => x.PermissionIds)
            .NotNull();
    }
}