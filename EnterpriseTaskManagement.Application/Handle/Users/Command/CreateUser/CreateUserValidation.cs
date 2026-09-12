using EnterpriseTaskManagement.Application.Features.Users.Command.CreateUser;
using FluentValidation;

namespace EnterpriseTaskManagement.Domain.Entities.Identity;
public class CreateUserValidation :AbstractValidator<CreateUserCommand>
{
    public CreateUserValidation()
    {
   
        RuleFor(x => x.Username)
            .NotEmpty().WithMessage("username là bắt buộc.")
            .Length(3, 20).WithMessage("Username phải có độ dài từ 3 đến 20 ký tự.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email là bắt buộc.")
            .EmailAddress().WithMessage("Định dạng email không hợp lệ.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Password là bắt buộc.")
            .MinimumLength(6).WithMessage("Password phải có ít nhất 6 ký tự.");

        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("First name là bắt buộc.")
            .MaximumLength(50).WithMessage("First name không được vượt quá 50 ký tự.");

        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage("Last name là bắt buộc.")
            .MaximumLength(50).WithMessage("Last name không được vượt quá 50 ký tự.");

        RuleFor(x => x.Gender)
            .IsInEnum().WithMessage("Gender không hợp lệ.");
    }
}