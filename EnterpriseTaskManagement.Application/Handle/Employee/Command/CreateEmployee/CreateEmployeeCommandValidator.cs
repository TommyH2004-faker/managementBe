using FluentValidation;

namespace EnterpriseTaskManagement.Application.Handle.Employee.Command.CreateEmployee;

public sealed class CreateEmployeeCommandValidator
    : AbstractValidator<CreateEmployeeCommand>
{
    public CreateEmployeeCommandValidator()
    {
        RuleFor(x => x.EmployeeCode)
            .NotEmpty()
            .When(x => !x.PendingUserId.HasValue || x.PendingUserId.Value == Guid.Empty)
            .WithMessage("Vui lòng nhập mã nhân viên.");

        RuleFor(x => x.EmployeeCode)
            .MinimumLength(4)
            .MaximumLength(50)
            .When(x => !string.IsNullOrWhiteSpace(x.EmployeeCode));

        RuleFor(x => x.FullName)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(255);

        RuleFor(x => x.DepartmentId)
            .NotEmpty();

        RuleFor(x => x.PositionId)
            .NotEmpty();

    }
}