using FluentValidation;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Command.AssignTaskCommand;
public sealed class AssignTaskCommandValidator
    : AbstractValidator<AssignTaskCommand>
{
    public AssignTaskCommandValidator()
    {
        RuleFor(x => x.TaskId)
            .NotEmpty();

        RuleFor(x => x.EmployeeIds)
            .NotNull();

        RuleForEach(x => x.EmployeeIds)
            .NotEmpty();
    }
}