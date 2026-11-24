using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.CreateProject;
using EnterpriseTaskManagement.Application.HandlerEvents.Projects;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.Kanban;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Project.Command.CreateProject;

public sealed class CreateProjectCommandHandler
    : IRequestHandler<CreateProjectCommand, Result<ProjectDetail>>
{
    private readonly IProjectRepository _projectRepository;
    private readonly IDepartmentRepository _departmentRepository;
    private readonly IKanbanBoardRepository _boardRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuditTrail _audit;
    private readonly IActivityTrail _activity;
    private readonly ICurrentUser _currentUser;
    private readonly IPublisher _publisher;

    public CreateProjectCommandHandler(
        IProjectRepository projectRepository,
        IDepartmentRepository departmentRepository,
        IKanbanBoardRepository boardRepository,
        IAuditTrail audit,
        IActivityTrail activity,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IPublisher publisher)
    {
        _projectRepository = projectRepository;
        _departmentRepository = departmentRepository;
        _boardRepository = boardRepository;
        _unitOfWork = unitOfWork;
        _audit = audit;
        _activity = activity;
        _currentUser = currentUser;
        _publisher = publisher;
    }

    public async Task<Result<ProjectDetail>> Handle(
        CreateProjectCommand request,
        CancellationToken cancellationToken)
    {
        // ============================================================
        // 0. Validate Department Active Status
        // ============================================================

        var department = await _departmentRepository.GetByIdAsync(
            request.DepartmentId,
            cancellationToken);

        if (department is null || department.IsDeleted)
        {
            return Result.Failure<ProjectDetail>(
                DepartmentError.NotFound);
        }

        if (!department.IsActive)
        {
            return Result.Failure<ProjectDetail>(
                DepartmentError.Inactive);
        }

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
        // 3. Add Project Members + Tự động thêm ManagerId (PM) vào ProjectMembers
        //
        // MemberIds là User.Id.
        // Project có thể chứa nhân viên thuộc nhiều phòng ban khác nhau.
        // Không kiểm tra Department ở đây.
        // ============================================================

        var managerMemberResult = project.EnsureManagerMember(request.ManagerId);
        if (managerMemberResult.IsFailure)
        {
            return Result.Failure<ProjectDetail>(managerMemberResult.Error);
        }

        foreach (var userId in request.MemberIds.Where(id => id != Guid.Empty && id != request.ManagerId).Distinct())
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
        await _audit.RecordAsync(
        AuditModule.ProjectManagement, AuditEntityType.Project, project.Id, AuditAction.Create,
        $"Tạo dự án '{request.Name}' (mã: {request.Code}).",
        newValues: new { project.Id, request.Code, request.Name, request.DepartmentId, request.ManagerId, MemberCount = request.MemberIds.Count, request.StartDate, request.EndDate, request.Priority },
        cancellationToken: cancellationToken);
        await _activity.RecordAsync(
        ActivityType.ProjectCreated, project.Id, $"Đã tạo dự án '{request.Name}'",
        cancellationToken: cancellationToken);
        // ============================================================
        // 6. Commit Project + Members + Board + Columns
        // ============================================================

        await _unitOfWork.SaveChangesAsync(
            cancellationToken);

        // Gửi thông báo PROJECT_MEMBER_ADDED tới từng thành viên (bao gồm PM nếu khác người tạo)
        var actorUserId = _currentUser.UserId ?? request.ManagerId;
        var notifiedUserIds = request.MemberIds
            .Append(request.ManagerId)
            .Where(id => id != Guid.Empty && id != actorUserId)
            .Distinct()
            .ToList();

        foreach (var memberUserId in notifiedUserIds)
        {
            await _publisher.Publish(
                new ProjectMemberAddedEvent(
                    project.Id,
                    memberUserId,
                    actorUserId,
                    project.Name),
                cancellationToken);
        }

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