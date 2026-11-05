using EnterpriseTaskManagement.Application.Features.Projects.Commands.ChangeProjectStatus;
using FluentValidation;

namespace EnterpriseTaskManagement.Application.Handle.Project.Command.ChangeProjectStatus;

public sealed class ChangeProjectStatusCommandValidator
    : AbstractValidator<ChangeProjectStatusCommand>
{
    public ChangeProjectStatusCommandValidator()
    {
        RuleFor(x => x.ProjectId).NotEmpty();
        RuleFor(x => x.Action).NotEmpty().Must(action =>
            new[] { "start", "complete", "cancel", "onhold", "resume", "reopen", "activate", "deactivate" }
                .Contains(action.Trim().ToLowerInvariant()));
    }
}
