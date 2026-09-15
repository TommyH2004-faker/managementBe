using FluentValidation;
namespace EnterpriseTaskManagement.Application.Features.Roles.Command.UpdateRole;
public class UpdateValidation : AbstractValidator<UpdateRoleCommand>
{
    public UpdateValidation()
    {
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Code is required.")
            .MaximumLength(50).WithMessage("Code must not exceed 50 characters.");

        RuleFor(x => x.DisplayName)
            .NotEmpty().WithMessage("Display Name is required.")
            .MaximumLength(100).WithMessage("Display Name must not exceed 100 characters.");

        RuleFor(x => x.Description)
            .MaximumLength(250).WithMessage("Description must not exceed 250 characters.");
    }
}