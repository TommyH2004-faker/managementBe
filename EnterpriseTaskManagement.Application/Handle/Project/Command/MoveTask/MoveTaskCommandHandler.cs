using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.MoveTask;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Project.Command.MoveTask;

public sealed class MoveTaskCommandHandler : IRequestHandler<MoveTaskCommand, Result>
{
    private readonly IProjectRepository _projectRepository;
    private readonly IUnitOfWork _unitOfWork;

    public MoveTaskCommandHandler(
        IProjectRepository projectRepository,
        IUnitOfWork unitOfWork)
    {
        _projectRepository = projectRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        MoveTaskCommand request,
        CancellationToken cancellationToken)
    {
        if (request.Position < 0)
        {
            return Result.Failure(CommonErrors.Validation);
        }

        var moved = await _projectRepository.MoveTaskAsync(
            request.TaskId,
            request.ColumnId,
            request.Position,
            cancellationToken);

        if (!moved)
        {
            return Result.Failure(ProjectErrors.TaskNotFound);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
