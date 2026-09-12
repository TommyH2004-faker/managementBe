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
            .Length(6)
            .Matches(@"^\d{6}$");
    }
}