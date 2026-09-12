using FluentValidation;

namespace EnterpriseTaskManagement.Application.Features.Auth.ChangePassword;

public sealed class ChangePasswordCommandValidator
    : AbstractValidator<ChangePasswordCommand>
{
    public ChangePasswordCommandValidator()
    {
        RuleFor(x => x.CurrentPassword)
            .NotEmpty()
            .WithMessage("Mật khẩu hiện tại không được để trống.");

        RuleFor(x => x.NewPassword)
            .NotEmpty()
            .WithMessage("Mật khẩu mới không được để trống.")
            .MinimumLength(6)
            .WithMessage("Mật khẩu mới phải có ít nhất 6 ký tự.");

        RuleFor(x => x.NewPassword)
            .NotEqual(x => x.CurrentPassword)
            .WithMessage(
                "Mật khẩu mới không được giống mật khẩu hiện tại.");
    }
}