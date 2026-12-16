using EnterpriseTaskManagement.Application.Features.Users.Command.CreateUser;
using FluentValidation;

namespace EnterpriseTaskManagement.Domain.Entities.Identity;
public class CreateUserValidation : AbstractValidator<CreateUserCommand>
{
    public CreateUserValidation()
    {
        RuleFor(x => x.Username)
            .NotEmpty().WithMessage("Tên đăng nhập là bắt buộc.")
            .Length(3, 30).WithMessage("Tên đăng nhập phải có độ dài từ 3 đến 30 ký tự.");

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email là bắt buộc.")
            .EmailAddress().WithMessage("Định dạng email không hợp lệ.");

        RuleFor(x => x.Password)
            .NotEmpty().WithMessage("Mật khẩu là bắt buộc.")
            .MinimumLength(6).WithMessage("Mật khẩu phải có ít nhất 6 ký tự.");

        RuleFor(x => x.FirstName)
            .NotEmpty().WithMessage("Tên là bắt buộc.")
            .MaximumLength(50).WithMessage("Tên không được vượt quá 50 ký tự.");

        RuleFor(x => x.LastName)
            .NotEmpty().WithMessage("Họ là bắt buộc.")
            .MaximumLength(50).WithMessage("Họ không được vượt quá 50 ký tự.");

        RuleFor(x => x.Gender)
            .IsInEnum().WithMessage("Giới tính không hợp lệ.");
    }
}