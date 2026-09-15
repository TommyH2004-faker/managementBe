using EnterpriseTaskManagement.Application.Features.Permissions.Command.UpdatePermission;
using FluentValidation;
namespace EnterpriseTaskManagement.Application.Features.Permissions.Command.UpdatePermission;
public class UpdatePermissionValidation : AbstractValidator<UpdatePermissionCommand>
{
    public UpdatePermissionValidation()
    {
        

        RuleFor(x => x.Module)
            .NotEmpty().WithMessage("Module is required.")
            .MaximumLength(50).WithMessage("Module must not exceed 50 characters.");

        RuleFor(x => x.Action)
            .NotEmpty().WithMessage("Action is required.")
            .MaximumLength(50).WithMessage("Action must not exceed 50 characters.");

        RuleFor(x => x.DisplayName)
            .NotEmpty().WithMessage("Display Name is required.")
            .MaximumLength(100).WithMessage("Display Name must not exceed 100 characters.");

        RuleFor(x => x.Description)
            .MaximumLength(250).WithMessage("Description must not exceed 250 characters.");
    }
}