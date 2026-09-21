
using EnterpriseTaskManagement.Application.Handle.kanbans.Command.CreateBoard;
using FluentValidation;

namespace EnterpriseTaskManagement.Application.Handle.kanbans.Command.CreateBoard;

public sealed class CreateBoardCommandValidator
    : AbstractValidator<CreateBoardCommand>
{
    public CreateBoardCommandValidator()
    {
        RuleFor(x => x.ProjectId)
            .NotEmpty()
            .WithMessage("ProjectId không hợp lệ.");

        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(150)
            .WithMessage("Tên board không hợp lệ.");

        RuleFor(x => x.Description)
            .MaximumLength(500)
            .When(x => x.Description is not null);
    }
}

