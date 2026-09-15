using EnterpriseTaskManagement.Application.Features.Permissions.Command.CreatePermisson;
using FluentValidation;
namespace EnterpriseTaskManagement.Application.Features.Permissions.Command.CreatePermisson;
public class CreatePermissionValidation : AbstractValidator<CreatePermissionCommand>
{
    public CreatePermissionValidation()
    {
        RuleFor(x => x.Code).NotEmpty().WithMessage("Code is required");
        RuleFor(x => x.module).NotEmpty().WithMessage("Module is required");
        RuleFor(x => x.action).NotEmpty().WithMessage("Action is required");
        RuleFor(x => x.displayName).NotEmpty().WithMessage("Display Name is required");
        RuleFor(x => x.description).NotEmpty().WithMessage("Description is required");
    }
}