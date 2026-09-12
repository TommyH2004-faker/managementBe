using EnterpriseTaskManagement.Application.Handle.Position.Command.CreatePosition;
using FluentValidation;

namespace EnterpriseTaskManagement.Application.Handle.Position.Command.CreatePosition;
 public class CreatePositionCommandValidator : AbstractValidator<CreatePositionCommand>
    {
        public CreatePositionCommandValidator()
        {
            RuleFor(x => x.Code)
                .NotEmpty()
                .WithMessage("Mã chức vụ không được để trống")
                .MaximumLength(50)
                .WithMessage("Mã chức vụ không được vượt quá 50 ký tự")
                .Matches(@"^[A-Z0-9_]+$")
                .WithMessage("Mã chức vụ chỉ được chứa chữ hoa, số và dấu gạch dưới");
 
            RuleFor(x => x.Name)
                .NotEmpty()
                .WithMessage("Tên chức vụ không được để trống")
                .MaximumLength(150)
                .WithMessage("Tên chức vụ không được vượt quá 150 ký tự");
 
            RuleFor(x => x.Description)
                .MaximumLength(500)
                .WithMessage("Mô tả không được vượt quá 500 ký tự");
 
          
        }
    }