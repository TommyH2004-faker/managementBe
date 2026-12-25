using EnterpriseTaskManagement.Application.Features.Auth.VerifyEmail;
using FluentValidation;

namespace EnterpriseTaskManagement.Application.Features.Auth.VerifyEmail;

public sealed class VerifyEmailCommandValidator
    : AbstractValidator<VerifyEmailCommand>
{
    public VerifyEmailCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress();

        RuleFor(x => x.Code)
            .NotEmpty()
            .MinimumLength(6)
            .MaximumLength(128)
            .Matches(@"^[A-Za-z0-9\-_]+$");
    }
}