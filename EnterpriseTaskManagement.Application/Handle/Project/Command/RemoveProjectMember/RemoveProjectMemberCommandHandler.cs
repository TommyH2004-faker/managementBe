using EnterpriseTaskManagement.Application.Handle.Project.Command.AddProjectMember;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Project.Command.RemoveProjectMember;

public sealed class RemoveProjectMemberCommandHandler
    : IRequestHandler<RemoveProjectMemberCommand, Result>
{
    private readonly IProjectRepository _projectRepository;
    private readonly IUnitOfWork _unitOfWork;

    public RemoveProjectMemberCommandHandler(
        IProjectRepository projectRepository,
        IUnitOfWork unitOfWork)
    {
        _projectRepository = projectRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        RemoveProjectMemberCommand request,
        CancellationToken cancellationToken)
    {
        // ============================================================
        // 1. Check Project
        // ============================================================

        var projectExists =
            await _projectRepository.ExistsAsync(
                request.ProjectId,
                cancellationToken);

        if (!projectExists)
        {
            return Result.Failure(
                ProjectErrors.ProjectNotFound);
        }

        // ============================================================
        // 2. Find ProjectMember
        // ============================================================

        var member =
            await _projectRepository.GetMemberAsync(
                request.ProjectId,
                request.UserId,
                cancellationToken);

        if (member is null)
        {
            return Result.Failure(
                ProjectErrors.ProjectMemberNotFound);
        }

        // ============================================================
        // 3. Already removed
        // ============================================================

        if (!member.IsActive)
        {
            return Result.Failure(
                ProjectErrors.ProjectMemberAlreadyRemoved);
        }

        // ============================================================
        // 4. Soft remove
        // ============================================================

        var removeResult = member.Remove();

        if (removeResult.IsFailure)
        {
            return Result.Failure(
                removeResult.Error);
        }

        // ============================================================
        // 5. Save
        // ============================================================

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}