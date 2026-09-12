using EnterpriseTaskManagement.Application.Handle.Position.Command.ActivePosition;
using FluentValidation;
namespace EnterpriseTaskManagement.Application.Handle.Position.Command.ActivePosition;
public class ActivatePositionCommandValidator : AbstractValidator<ActivatePositionCommand>
    {
        public ActivatePositionCommandValidator()
        {
            RuleFor(x => x.Id)
                .NotEmpty()
                .WithMessage("ID chức vụ không được để trống");
        }
    }