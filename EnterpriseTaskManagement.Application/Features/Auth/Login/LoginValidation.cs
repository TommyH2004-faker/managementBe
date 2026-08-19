using EnterpriseTaskManagement.Application.Features.Auth.Login;

namespace EnterpriseTaskManagement.Application.Abstractions.Logging;
using FluentValidation;
public sealed class LoginCommandValidator 
    : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Username)
            .NotEmpty()
            .WithMessage("Username is required.")
            .MaximumLength(255)
            .WithMessage("Username is too long.");

        RuleFor(x => x.Password)
            .NotEmpty()
            .WithMessage("Password is required.")
            .MinimumLength(6)
            .WithMessage("Invalid credentials.");
    }
}