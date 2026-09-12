using EnterpriseTaskManagement.Application.Features.Department.Commands.Create;
using FluentValidation;

namespace EnterpriseTaskManagement.Application.Handle.Department.command.Create
{
    public class CreateDeparmentValidation : AbstractValidator<CreateDepartmentCommand>
    {
        public CreateDeparmentValidation()
        {
            RuleFor(x => x.Code)
                .NotEmpty().WithMessage("Code is required.")
                .MaximumLength(50).WithMessage("Code không được vượt quá 50 ký tự.");

            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Name is required.")
                .MaximumLength(150).WithMessage("Name không được vượt quá 150 ký tự.");

            RuleFor(x => x.Description)
                .MaximumLength(500).WithMessage("Description không được vượt quá 500 ký tự.");
        }
    }
}