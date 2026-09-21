using EnterpriseTaskManagement.Application.Features.Projects.Commands.CreateProject;
using FluentValidation;
namespace EnterpriseTaskManagement.Application.Handle.Project.Command.CreateProject;
public class CreateProjectValidation : AbstractValidator<CreateProjectCommand>
{
    public CreateProjectValidation()
    {
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Project code là bắt buộc.")
            .MaximumLength(50).WithMessage("Project code không được vượt quá 50 ký tự.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Project name là bắt buộc.")
            .MaximumLength(100).WithMessage("Project name không được vượt quá 100 ký tự.");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Project description không được vượt quá 500 ký tự.");

        RuleFor(x => x.DepartmentId)
            .NotEmpty().WithMessage("Department ID là bắt buộc.");

        RuleFor(x => x.ManagerId)
            .NotEmpty().WithMessage("Manager ID là bắt buộc.");
        RuleFor(x => x.Priority)
            .IsInEnum().WithMessage("project priority không hợp lệ.");
        RuleFor(x => x.StartDate)
            .LessThanOrEqualTo(x => x.EndDate ?? DateTime.MaxValue)
            .WithMessage("Start date phải nhỏ hơn hoặc bằng ngày kết thúc.");
    }
}