using EnterpriseTaskManagement.Application.Abstractions.Auditing;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Application.Features.Projects.Commands.CreateProject;
using EnterpriseTaskManagement.Application.Handle.Department;
using EnterpriseTaskManagement.Application.HandlerEvents.Projects;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Entities.Kanban;
using EnterpriseTaskManagement.Domain.Enums.AuditEnum;
using EnterpriseTaskManagement.Domain.Enums.OrganizationEnum;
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
    private readonly IDepartmentMemberRepository? _departmentMemberRepository;
    private readonly IEmployeeProfileRepository? _employeeProfileRepository;

    public CreateProjectCommandHandler(
        IProjectRepository projectRepository,
        IDepartmentRepository departmentRepository,
        IKanbanBoardRepository boardRepository,
        IAuditTrail audit,
        IActivityTrail activity,
        IUnitOfWork unitOfWork,
        ICurrentUser currentUser,
        IPublisher publisher,
        IDepartmentMemberRepository? departmentMemberRepository = null,
        IEmployeeProfileRepository? employeeProfileRepository = null)
    {
        _projectRepository = projectRepository;
        _departmentRepository = departmentRepository;
        _boardRepository = boardRepository;
        _unitOfWork = unitOfWork;
        _audit = audit;
        _activity = activity;
        _currentUser = currentUser;
        _publisher = publisher;
        _departmentMemberRepository = departmentMemberRepository;
        _employeeProfileRepository = employeeProfileRepository;
    }

    public async Task<Result<ProjectDetail>> Handle(
        CreateProjectCommand request,
        CancellationToken cancellationToken)
    {
        var department = await _departmentRepository.GetByIdAsync(
            request.DepartmentId,
            cancellationToken);

        if (department is null || department.IsDeleted)
        {
            return Result.Failure<ProjectDetail>(DepartmentError.NotFound);
        }

        if (!department.IsActive)
        {
            return Result.Failure<ProjectDetail>(DepartmentError.Inactive);
        }

        if (await _projectRepository.ExistsByCodeAsync(request.Code, cancellationToken))
        {
            return Result.Failure<ProjectDetail>(ProjectErrors.ProjectCodeDuplicate);
        }

        var projectResult = EnterpriseTaskManagement.Domain.Entities.ProjectManagement.Project.Create(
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

        var project = projectResult.Value!;

        // 1. BẮT BUỘC Quản lý dự án (Project.ManagerId) là thành viên dự án với vai trò ProjectManager
        var managerMemberResult = project.EnsureManagerMember(request.ManagerId);
        if (managerMemberResult.IsFailure)
        {
            return Result.Failure<ProjectDetail>(managerMemberResult.Error);
        }

        // 2. BẮT BUỘC Trưởng phòng / Quản lý của phòng ban chủ quản (ManagerUserId / Head / Chức vụ Manager) là thành viên dự án
        var mandatoryMemberIds = new HashSet<Guid>();
        var (resolvedDeptMgrId, _) = await DepartmentManagerSyncHelper.GetExistingDepartmentManagerAsync(
            department,
            _departmentMemberRepository,
            _employeeProfileRepository,
            cancellationToken);

        if (resolvedDeptMgrId.HasValue && resolvedDeptMgrId.Value != Guid.Empty)
        {
            mandatoryMemberIds.Add(resolvedDeptMgrId.Value);
        }

        if (department.ManagerUserId.HasValue && department.ManagerUserId.Value != Guid.Empty)
        {
            mandatoryMemberIds.Add(department.ManagerUserId.Value);
        }

        if (_departmentMemberRepository is not null)
        {
            var deptMembers = await _departmentMemberRepository.GetMembersByDepartmentIdAsync(
                department.Id,
                cancellationToken);
            foreach (var head in deptMembers.Where(m => m.IsActive && m.Role == DepartmentMemberRole.Head))
            {
                if (head.UserId != Guid.Empty)
                    mandatoryMemberIds.Add(head.UserId);
            }
        }

        // 3. Gộp danh sách thành viên bắt buộc + thành viên được chọn thêm
        var allAdditionalUserIds = mandatoryMemberIds
            .Concat(request.MemberIds ?? Array.Empty<Guid>())
            .Where(id => id != Guid.Empty && id != request.ManagerId)
            .Distinct()
            .ToList();

        foreach (var userId in allAdditionalUserIds)
        {
            var memberResult = project.AddMember(userId);
            if (memberResult.IsFailure)
            {
                return Result.Failure<ProjectDetail>(memberResult.Error);
            }
        }

        await _projectRepository.AddAsync(project, cancellationToken);

        var boardResult = KanbanBoard.Create(
            project.Id,
            "Main Board",
            "Bảng Kanban mặc định của dự án.");

        if (boardResult.IsFailure)
            return Result.Failure<ProjectDetail>(boardResult.Error);

        var board = boardResult.Value!;
        var setDefaultResult = board.SetDefault();
        if (setDefaultResult.IsFailure)
            return Result.Failure<ProjectDetail>(setDefaultResult.Error);

        var columnsResult = board.CreateDefaultColumns();
        if (columnsResult.IsFailure)
            return Result.Failure<ProjectDetail>(columnsResult.Error);

        await _boardRepository.AddAsync(board, cancellationToken);

        await _audit.RecordAsync(
            AuditModule.ProjectManagement,
            AuditEntityType.Project,
            project.Id,
            AuditAction.Create,
            $"Tạo dự án '{request.Name}' (mã: {request.Code}).",
            newValues: new
            {
                project.Id,
                request.Code,
                request.Name,
                request.DepartmentId,
                request.ManagerId,
                MemberCount = project.Members.Count(m => m.IsActive),
                request.StartDate,
                request.EndDate,
                request.Priority
            },
            cancellationToken: cancellationToken);

        await _activity.RecordAsync(
            ActivityType.ProjectCreated,
            project.Id,
            $"Đã tạo dự án '{request.Name}'",
            cancellationToken: cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var actorUserId = _currentUser.UserId ?? request.ManagerId;
        var notifiedUserIds = allAdditionalUserIds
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

        var detail = await _projectRepository.GetDetailAsync(project.Id, cancellationToken);
        return detail is not null
            ? Result.Success(detail)
            : Result.Failure<ProjectDetail>(ProjectErrors.ProjectNotFound);
    }
}
