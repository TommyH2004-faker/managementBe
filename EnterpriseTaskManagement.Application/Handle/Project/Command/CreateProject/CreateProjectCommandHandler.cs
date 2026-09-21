using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.CreateProject;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.Kanban;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Project.Command.CreateProject;

public sealed class CreateProjectCommandHandler
    : IRequestHandler<CreateProjectCommand, Result<ProjectDetail>>
{
    private readonly IProjectRepository _projectRepository;
    private readonly IKanbanBoardRepository _boardRepository;
    private readonly IUnitOfWork _unitOfWork;

    public CreateProjectCommandHandler(
        IProjectRepository projectRepository,
        IKanbanBoardRepository boardRepository,
        IUnitOfWork unitOfWork)
    {
        _projectRepository = projectRepository;
        _boardRepository = boardRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<ProjectDetail>> Handle(
        CreateProjectCommand request,
        CancellationToken cancellationToken)
    {
        // ============================================================
        // 1. Check duplicate project code
        // ============================================================

        if (await _projectRepository.ExistsByCodeAsync(
                request.Code,
                cancellationToken))
        {
            return Result.Failure<ProjectDetail>(
                ProjectErrors.ProjectCodeDuplicate);
        }

        // ============================================================
        // 2. Create Project
        // ============================================================

        var projectResult =
            EnterpriseTaskManagement.Domain.Entities.ProjectManagement.Project.Create(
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
            return Result.Failure<ProjectDetail>(
                projectResult.Error);
        }

        var project = projectResult.Value!;

        // ============================================================
        // 3. Add Project Members
        //
        // MemberIds là User.Id.
        // Project có thể chứa nhân viên thuộc nhiều phòng ban khác nhau.
        // Không kiểm tra Department ở đây.
        // ============================================================

        foreach (var userId in request.MemberIds.Distinct())
        {
            var memberResult = project.AddMember(userId);

            if (memberResult.IsFailure)
            {
                return Result.Failure<ProjectDetail>(
                    memberResult.Error);
            }
        }

        await _projectRepository.AddAsync(
            project,
            cancellationToken);

        // ============================================================
        // 4. Create Default Kanban Board
        // ============================================================

        var boardResult = KanbanBoard.Create(
            project.Id,
            "Main Board",
            "Bảng Kanban mặc định của dự án.");

        if (boardResult.IsFailure)
        {
            return Result.Failure<ProjectDetail>(
                boardResult.Error);
        }

        var board = boardResult.Value!;

        var setDefaultResult = board.SetDefault();

        if (setDefaultResult.IsFailure)
        {
            return Result.Failure<ProjectDetail>(
                setDefaultResult.Error);
        }

        // ============================================================
        // 5. Create Default Kanban Columns
        // ============================================================

        var columnsResult = board.CreateDefaultColumns();

        if (columnsResult.IsFailure)
        {
            return Result.Failure<ProjectDetail>(
                columnsResult.Error);
        }

        await _boardRepository.AddAsync(
            board,
            cancellationToken);

        // ============================================================
        // 6. Commit Project + Members + Board + Columns
        // ============================================================

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        // ============================================================
        // 7. Load Project Detail
        // ============================================================

        var detail = await _projectRepository.GetDetailAsync(
            project.Id,
            cancellationToken);

        return detail is not null
            ? Result.Success(detail)
            : Result.Failure<ProjectDetail>(
                ProjectErrors.ProjectNotFound);
    }
}