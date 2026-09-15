using EnterpriseTaskManagement.Application.Handle.Users.Command.UpdateUserCommand;
using FluentValidation;

namespace EnterpriseTaskManagement.Application.Handle.Users.Command.UpdateUserCommand;

public sealed class UpdateUserAccessCommandValidator
    : AbstractValidator<UpdateUserAccessCommand>
{
    public UpdateUserAccessCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty();

        RuleFor(x => x.Username)
            .NotEmpty()
            .MaximumLength(100);

        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(255);

        RuleFor(x => x.FullName)
            .NotEmpty()
            .MaximumLength(150);

        RuleFor(x => x.Status)
            .InclusiveBetween(1, 5);

        RuleFor(x => x.RoleIds)
            .NotNull();

        RuleForEach(x => x.RoleIds)
            .NotEmpty();
    }
}