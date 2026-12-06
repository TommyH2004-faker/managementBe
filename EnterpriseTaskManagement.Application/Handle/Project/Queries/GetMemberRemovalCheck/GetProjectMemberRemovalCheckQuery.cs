using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Common;
using EnterpriseTaskManagement.Application.Common.Authorization;
using EnterpriseTaskManagement.Application.Handle.Department;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using MediatR;
using DomainTaskStatus = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

namespace EnterpriseTaskManagement.Application.Handle.Project.Queries.GetMemberRemovalCheck;

[AuthorizePermission(PermissionConstants.ProjectMember.View)]
public sealed record GetProjectMemberRemovalCheckQuery(
    Guid ProjectId,
    Guid UserId) : IRequest<Result<MemberRemovalCheckDto>>;

public sealed record IncompleteTaskSummaryDto(
    Guid Id,
    string Title,
    string Status,
    DateTime? DueDate);

public sealed record MemberRemovalCheckDto(
    bool CanRemove,
    string? BlockReason,
    int IncompleteTaskCount,
    int CompletedTaskCount,
    Guid? SuggestedAssigneeUserId,
    IReadOnlyList<IncompleteTaskSummaryDto> IncompleteTasks);

public sealed class GetProjectMemberRemovalCheckQueryHandler
    : IRequestHandler<GetProjectMemberRemovalCheckQuery, Result<MemberRemovalCheckDto>>
{
    private readonly IProjectRepository _projectRepository;
    private readonly ITaskAssignmentRepository _taskAssignmentRepository;
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly ICurrentUser _currentUser;
    private readonly IDepartmentRepository? _departmentRepository;
    private readonly IDepartmentMemberRepository? _departmentMemberRepository;
    private readonly IEmployeeProfileRepository? _employeeProfileRepository;
    private readonly IProjectAccessService? _projectAccessService;

    public GetProjectMemberRemovalCheckQueryHandler(
        IProjectRepository projectRepository,
        ITaskAssignmentRepository taskAssignmentRepository,
        ITaskItemRepository taskItemRepository,
        ICurrentUser currentUser,
        IDepartmentRepository? departmentRepository = null,
        IDepartmentMemberRepository? departmentMemberRepository = null,
        IEmployeeProfileRepository? employeeProfileRepository = null,
        IProjectAccessService? projectAccessService = null)
    {
        _projectRepository = projectRepository;
        _taskAssignmentRepository = taskAssignmentRepository;
        _taskItemRepository = taskItemRepository;
        _currentUser = currentUser;
        _departmentRepository = departmentRepository;
        _departmentMemberRepository = departmentMemberRepository;
        _employeeProfileRepository = employeeProfileRepository;
        _projectAccessService = projectAccessService;
    }

    public async Task<Result<MemberRemovalCheckDto>> Handle(
        GetProjectMemberRemovalCheckQuery request,
        CancellationToken cancellationToken)
    {
        if (_currentUser.UserId is not Guid actorUserId || actorUserId == Guid.Empty)
            return Result.Failure<MemberRemovalCheckDto>(CommonErrors.Unauthorized);

        var project = await _projectRepository.GetByIdAsync(request.ProjectId, cancellationToken);
        if (project is null || project.IsDeleted)
            return Result.Failure<MemberRemovalCheckDto>(ProjectErrors.ProjectNotFound);

        bool isManager = project.ManagerId == actorUserId ||
            (_projectAccessService is not null &&
             await _projectAccessService.IsProjectManagerAsync(project.Id, actorUserId, cancellationToken));

        if (!_currentUser.IsAdmin && !isManager)
        {
            return Result.Failure<MemberRemovalCheckDto>(new Error(
                "ProjectMember.RemoveForbidden",
                "Chỉ Quản lý dự án hoặc Quản trị viên mới có quyền kiểm tra và gỡ thành viên khỏi dự án.",
                ErrorType.Forbidden));
        }

        var member = await _projectRepository.GetMemberAsync(request.ProjectId, request.UserId, cancellationToken);
        if (member is null || !member.IsActive)
            return Result.Failure<MemberRemovalCheckDto>(ProjectErrors.ProjectMemberNotFound);

        var candidateIds = new HashSet<Guid> { request.UserId, member.EmployeeId };
        if (member.User?.EmployeeProfile is not null)
        {
            candidateIds.Add(member.User.EmployeeProfile.Id);
            candidateIds.Add(member.User.EmployeeProfile.UserId);
        }
        if (_employeeProfileRepository is not null)
        {
            var profile = await _employeeProfileRepository.GetByUserIdAsync(request.UserId, cancellationToken);
            if (profile is not null)
            {
                candidateIds.Add(profile.Id);
                candidateIds.Add(profile.UserId);
            }
        }
        candidateIds.Remove(Guid.Empty);

        // 1. Kiểm tra PM dự án
        if (candidateIds.Contains(project.ManagerId))
        {
            return Result.Success(new MemberRemovalCheckDto(
                CanRemove: false,
                BlockReason: "Không thể xóa Quản lý dự án (PM) khỏi dự án. Vui lòng chuyển giao vai trò Quản lý dự án cho người khác trước.",
                IncompleteTaskCount: 0,
                CompletedTaskCount: 0,
                SuggestedAssigneeUserId: project.ManagerId,
                IncompleteTasks: Array.Empty<IncompleteTaskSummaryDto>()));
        }

        // 2. Kiểm tra Trưởng phòng chủ quản của phòng ban sở hữu dự án
        if (_departmentRepository is not null && project.DepartmentId != Guid.Empty)
        {
            var dept = await _departmentRepository.GetByIdAsync(project.DepartmentId, cancellationToken);
            if (dept is not null)
            {
                var (deptHeadUserId, _) = await DepartmentManagerSyncHelper.GetExistingDepartmentManagerAsync(
                    dept,
                    _departmentMemberRepository,
                    _employeeProfileRepository,
                    cancellationToken);

                var deptHeadIds = new HashSet<Guid>();
                if (dept.ManagerUserId.HasValue && dept.ManagerUserId.Value != Guid.Empty)
                    deptHeadIds.Add(dept.ManagerUserId.Value);

                if (deptHeadUserId.HasValue && deptHeadUserId.Value != Guid.Empty)
                {
                    deptHeadIds.Add(deptHeadUserId.Value);
                    if (_employeeProfileRepository is not null)
                    {
                        var headProf = await _employeeProfileRepository.GetByUserIdAsync(deptHeadUserId.Value, cancellationToken);
                        if (headProf is not null)
                        {
                            deptHeadIds.Add(headProf.Id);
                            deptHeadIds.Add(headProf.UserId);
                        }
                    }
                }

                if (candidateIds.Overlaps(deptHeadIds))
                {
                    return Result.Success(new MemberRemovalCheckDto(
                        CanRemove: false,
                        BlockReason: "Không thể xóa Trưởng phòng chủ quản khỏi dự án của phòng ban (thành viên bắt buộc).",
                        IncompleteTaskCount: 0,
                        CompletedTaskCount: 0,
                        SuggestedAssigneeUserId: project.ManagerId,
                        IncompleteTasks: Array.Empty<IncompleteTaskSummaryDto>()));
                }
            }
        }

        // 3. Đếm task chưa hoàn thành vs task đã hoàn thành
        var seenAssignmentTaskIds = new HashSet<Guid>();
        var incompleteList = new List<IncompleteTaskSummaryDto>();
        int completedCount = 0;

        foreach (var cid in candidateIds)
        {
            var assignments = await _taskAssignmentRepository.GetActiveByProjectAndAssigneeAsync(
                request.ProjectId,
                cid,
                cancellationToken) ?? new List<Domain.Entities.TaskManagement.TaskAssignment>();

            foreach (var assignment in assignments)
            {
                if (!seenAssignmentTaskIds.Add(assignment.TaskId))
                    continue;

                var task = await _taskItemRepository.GetByIdAsync(assignment.TaskId, cancellationToken);
                if (task is null || task.IsDeleted)
                    continue;

                if (task.Status == DomainTaskStatus.Done)
                {
                    completedCount++;
                }
                else
                {
                    incompleteList.Add(new IncompleteTaskSummaryDto(
                        task.Id,
                        task.Title,
                        task.Status.ToString(),
                        task.DueDate));
                }
            }
        }

        return Result.Success(new MemberRemovalCheckDto(
            CanRemove: true,
            BlockReason: null,
            IncompleteTaskCount: incompleteList.Count,
            CompletedTaskCount: completedCount,
            SuggestedAssigneeUserId: project.ManagerId != Guid.Empty ? project.ManagerId : null,
            IncompleteTasks: incompleteList));
    }
}
