using FluentValidation;
namespace EnterpriseTaskManagement.Application.Handle.kanbans.Command;
public class CreateBoardTaskValidation : AbstractValidator<CreateBoardTaskCommand>
{
    public CreateBoardTaskValidation()
    {
        
        RuleFor(x => x.ProjectId).NotEmpty().WithMessage("ProjectId is required.");
        RuleFor(x => x.BoardId).NotEmpty().WithMessage("BoardId is required.");
        RuleFor(x => x.ColumnId).NotEmpty().WithMessage("ColumnId is required.");
        RuleFor(x => x.Title).NotEmpty().WithMessage("Title is required.");
        RuleFor(x => x.Description).NotEmpty().WithMessage("Description is required.");
        RuleFor(x => x.Priority).InclusiveBetween(1, 5).WithMessage("Priority must be between 1 and 5.");
        RuleFor(x => x.DueDate).LessThanOrEqualTo(x => x.DueDate).WithMessage("Due date must be in the future.");
    }
}