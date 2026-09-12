using FluentValidation;
namespace EnterpriseTaskManagement.Application.Handle.Position.Command.UpdatePosition;
public class UpdatePositionCommandValidator : AbstractValidator<UpdatePositionCommand>
    {
        public UpdatePositionCommandValidator()
        {
            RuleFor(x => x.Id)
                .NotEmpty()
                .WithMessage("ID chức vụ không được để trống");
 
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