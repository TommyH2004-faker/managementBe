using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.CreateProject;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Enums;
using MediatR;
using ProjectEntity = EnterpriseTaskManagement.Domain.Entities.ProjectManagement.Project;

namespace EnterpriseTaskManagement.Application.Handle.Project.Command.CreateProject;

public sealed class CreateProjectCommandHandler : IRequestHandler<CreateProjectCommand, Result<ProjectDetail>>
{
    private readonly IProjectRepository _projectRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateProjectCommandHandler(
        IProjectRepository projectRepository,
        IUnitOfWork unitOfWork)
    {
        _projectRepository = projectRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<ProjectDetail>> Handle(
        CreateProjectCommand request,
        CancellationToken cancellationToken)
    {
        if (await _projectRepository.ExistsByCodeAsync(request.Code, cancellationToken))
        {
            return Result.Failure<ProjectDetail>(ProjectErrors.ProjectCodeDuplicate);
        }

        var projectResult = ProjectEntity.Create(
            request.Code,
            request.Name,
            request.Description,
            request.DepartmentId,
            request.ManagerId,
            request.StartDate,
            request.EndDate,
            request.Priority);

        if (projectResult.IsFailure)
        {
            return Result.Failure<ProjectDetail>(projectResult.Error);
        }

        await _projectRepository.AddAsync(
            projectResult.Value!,
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var project = await _projectRepository.GetDetailAsync(
            projectResult.Value!.Id,
            cancellationToken);

        return project is not null
            ? Result.Success(project)
            : Result.Failure<ProjectDetail>(ProjectErrors.ProjectNotFound);
    }
}
