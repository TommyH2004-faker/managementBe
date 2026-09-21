using EnterpriseTaskManagement.Application.Features.Projects.Commands.UpdateProject;
using FluentValidation;

public class UpdateProjectValidation : AbstractValidator<UpdateProjectCommand>
{
    public UpdateProjectValidation()
    {
        RuleFor(x => x.ProjectId)
            .NotEmpty().WithMessage("Project ID là bắt buộc.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Project name là bắt buộc.")
            .MaximumLength(100).WithMessage("Project tên không được vượt quá 100 ký tự.");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Project mô tả không được vượt quá 500 ký tự.");

        RuleFor(x => x.StartDate)
            .LessThanOrEqualTo(x => x.EndDate ?? DateTime.MaxValue)
            .WithMessage("Start date phải nhỏ hơn hoặc bằng ngày kết thúc.");
        RuleFor(x => x.EndDate)
            .GreaterThanOrEqualTo(x => x.StartDate)
            .When(x => x.EndDate.HasValue)
            .WithMessage("End date phải lớn hơn hoặc bằng ngày bắt đầu.");
        RuleFor(x => x.Priority)
            .IsInEnum().WithMessage("project priority không hợp lệ.");
    }
}