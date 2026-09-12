using EnterpriseTaskManagement.Application.Handle.Position.Command.DeactivePosition;
using FluentValidation;
namespace EnterpriseTaskManagement.Application.Handle.Position.Command.DeactivePosition;
public class DeactivatePositionCommandValidator : AbstractValidator<DeactivatePositionCommand>
    {
        public DeactivatePositionCommandValidator()
        {
            RuleFor(x => x.Id)
                .NotEmpty()
                .WithMessage("ID chức vụ không được để trống");
        }
    }