using EnterpriseTaskManagement.Application.Features.Projects.Commands.CreateProject;
using FluentValidation;

namespace EnterpriseTaskManagement.Application.Handle.Project.Command.CreateProject;

public class CreateProjectValidation : AbstractValidator<CreateProjectCommand>
{
    public CreateProjectValidation()
    {
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Vui lòng nhập mã dự án.")
            .MaximumLength(50).WithMessage("Mã dự án không được vượt quá 50 ký tự.");

        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Vui lòng nhập tên dự án.")
            .MaximumLength(100).WithMessage("Tên dự án không được vượt quá 100 ký tự.");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Mô tả dự án không được vượt quá 500 ký tự.");

        RuleFor(x => x.DepartmentId)
            .NotEmpty().WithMessage("Vui lòng chọn phòng ban chủ quản.");

        RuleFor(x => x.ManagerId)
            .NotEmpty().WithMessage("Vui lòng chọn Quản lý dự án.");

        RuleFor(x => x.Priority)
            .IsInEnum().WithMessage("Độ ưu tiên dự án không hợp lệ.");

        RuleFor(x => x.StartDate)
            .LessThanOrEqualTo(x => x.EndDate ?? DateTime.MaxValue)
            .WithMessage("Ngày bắt đầu phải nhỏ hơn hoặc bằng ngày kết thúc.");
    }
}
