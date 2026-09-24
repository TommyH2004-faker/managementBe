using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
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
        // 1. Check project exists
        var projectExists = await _projectRepository.ExistsAsync(
            request.ProjectId,
            cancellationToken);

        if (!projectExists)
            return Result.Failure(ProjectErrors.ProjectNotFound);

        // 2. Check user
        var user = await _userRepository.GetByIdAsync(
            request.UserId,
            cancellationToken);

        if (user is null)
            return Result.Failure(ProjectErrors.ProjectMemberUserNotFound);

        // 3. Check employee profile
        var employee = await _employeeProfileRepository.GetByUserIdAsync(
            request.UserId,
            cancellationToken);

        if (employee is null)
            return Result.Failure(ProjectErrors.ProjectMemberEmployeeNotFound);

        // 4. Check existing member
        var existingMember = await _projectRepository.GetMemberAsync(
            request.ProjectId,
            request.UserId,
            cancellationToken);

        if (existingMember is not null)
        {
            if (existingMember.IsActive)
                return Result.Failure(
                    ProjectErrors.ProjectMemberAlreadyExists);

            var restoreResult = existingMember.Restore();

            if (restoreResult.IsFailure)
                return Result.Failure(restoreResult.Error);

            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return Result.Success();
        }

        // 5. Create ProjectMember directly
        var memberResult = ProjectMember.Create(
            request.ProjectId,
            request.UserId);

        if (memberResult.IsFailure)
            return Result.Failure(memberResult.Error);

        await _projectRepository.AddMemberAsync(
            memberResult.Value,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}