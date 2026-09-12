using EnterpriseTaskManagement.Application.Features.Projects.Commands.ChangeProjectStatus;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Project.Command.ChangeProjectStatus;

public sealed class ChangeProjectStatusCommandHandler : IRequestHandler<ChangeProjectStatusCommand, Result>
{
    private readonly IProjectRepository _projectRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ChangeProjectStatusCommandHandler(
        IProjectRepository projectRepository,
        IUnitOfWork unitOfWork)
    {
        _projectRepository = projectRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        ChangeProjectStatusCommand request,
        CancellationToken cancellationToken)
    {
        var project = await _projectRepository.GetByIdAsync(
            request.ProjectId,
            cancellationToken);

        if (project is null)
        {
            return Result.Failure(ProjectErrors.ProjectNotFound);
        }

        var result = request.Action.ToLowerInvariant() switch
        {
            "start"      => project.Start(),
            "complete"   => project.Complete(),
            "cancel"     => project.Cancel(),
            "onhold"     => project.PutOnHold(),
            "resume"     => project.Resume(),
            "activate"   => project.Activate(),
            "deactivate" => project.Deactivate(),
            _ => Result.Failure(ProjectErrors.InvalidProjectAction)
        };

        if (result.IsFailure)
            return result;

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
