using EnterpriseTaskManagement.Application.Handle.Users.Command.UpdateUserRoles;
using FluentValidation;

namespace EnterpriseTaskManagement.Application.Handle.Users.Command.UpdateUserRoles;
public sealed class UpdateUserRolesCommandValidator
    : AbstractValidator<UpdateUserRolesCommand>
{
    public UpdateUserRolesCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty();

        RuleFor(x => x.RoleIds)
            .NotNull();
    }
}