using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Project.Command.AddProjectMember;

public sealed class AddProjectMemberCommandHandler
    : IRequestHandler<AddProjectMemberCommand, Result>
{
    private readonly IProjectRepository _projectRepository;
    private readonly IUserRepository _userRepository;
    private readonly IEmployeeProfileRepository _employeeProfileRepository;
    private readonly IUnitOfWork _unitOfWork;

    public AddProjectMemberCommandHandler(
        IProjectRepository projectRepository,
        IUserRepository userRepository,
        IEmployeeProfileRepository employeeProfileRepository,
        IUnitOfWork unitOfWork)
    {
        _projectRepository = projectRepository;
        _userRepository = userRepository;
        _employeeProfileRepository = employeeProfileRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(
        AddProjectMemberCommand request,
        CancellationToken cancellationToken)
    {
        // ============================================================
        // 1. Validate Project
        // ============================================================

        var project = await _projectRepository.GetByIdAsync(
            request.ProjectId,
            cancellationToken);

        if (project is null)
        {
            return Result.Failure(
                ProjectErrors.ProjectNotFound);
        }

        // ============================================================
        // 2. Validate User
        // ============================================================

        var user = await _userRepository.GetByIdAsync(
            request.UserId,
            cancellationToken);

        if (user is null)
        {
            return Result.Failure(
                ProjectErrors.ProjectMemberUserNotFound);
        }

        // ============================================================
        // 3. Validate EmployeeProfile
        // ============================================================

        var employee =
            await _employeeProfileRepository.GetByUserIdAsync(
                request.UserId,
                cancellationToken);

        if (employee is null)
        {
            return Result.Failure(
                ProjectErrors.ProjectMemberEmployeeNotFound);
        }

        // ============================================================
        // 4. Check existing membership
        // ============================================================

        var existingMember =
            await _projectRepository.GetMemberAsync(
                request.ProjectId,
                request.UserId,
                cancellationToken);

        if (existingMember is not null)
        {
            // --------------------------------------------------------
            // Already active
            // --------------------------------------------------------

            if (existingMember.IsActive)
            {
                return Result.Failure(
                    ProjectErrors.ProjectMemberAlreadyExists);
            }

            // --------------------------------------------------------
            // Previously removed -> restore
            // --------------------------------------------------------

            var restoreResult = existingMember.Restore();

            if (restoreResult.IsFailure)
            {
                return Result.Failure(
                    restoreResult.Error);
            }

            await _unitOfWork.SaveChangesAsync(
                cancellationToken);

            return Result.Success();
        }

        // ============================================================
        // 5. Create new ProjectMember
        // ============================================================

        var memberResult = project.AddMember(
            request.UserId);

        if (memberResult.IsFailure)
        {
            return Result.Failure(
                memberResult.Error);
        }

        // ============================================================
        // 6. Save
        // ============================================================

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        return Result.Success();
    }
}