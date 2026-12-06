using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using MediatR;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Queries.WorkLog.GetTaskWorkLogs;

public sealed record WorkLogDto(
    Guid Id,
    Guid TaskId,
    Guid EmployeeId,
    string EmployeeName,
    DateTime StartTime,
    DateTime EndTime,
    decimal Hours,
    string Description,
    DateTime CreatedAt,
    bool CanEdit
);

public sealed record TaskWorkLogSummaryDto(
    Guid TaskId,
    decimal TotalHours,
    decimal EstimateHour,
    IReadOnlyList<WorkLogDto> WorkLogs
);

public sealed record GetTaskWorkLogsQuery(Guid TaskId) : IRequest<Result<TaskWorkLogSummaryDto>>;

public sealed class GetTaskWorkLogsQueryHandler : IRequestHandler<GetTaskWorkLogsQuery, Result<TaskWorkLogSummaryDto>>
{
    private readonly IWorkLogRepository _workLogRepository;
    private readonly ITaskItemRepository _taskItemRepository;
    private readonly IProjectRepository _projectRepository;
    private readonly IUserRepository _userRepository;
    private readonly IProjectAccessService _projectAccessService;
    private readonly ICurrentUser _currentUser;

    public GetTaskWorkLogsQueryHandler(
        IWorkLogRepository workLogRepository,
        ITaskItemRepository taskItemRepository,
        IProjectRepository projectRepository,
        IUserRepository userRepository,
        IProjectAccessService projectAccessService,
        ICurrentUser currentUser)
    {
        _workLogRepository = workLogRepository;
        _taskItemRepository = taskItemRepository;
        _projectRepository = projectRepository;
        _userRepository = userRepository;
        _projectAccessService = projectAccessService;
        _currentUser = currentUser;
    }

    public async Task<Result<TaskWorkLogSummaryDto>> Handle(GetTaskWorkLogsQuery request, CancellationToken cancellationToken)
    {
        var task = await _taskItemRepository.GetByIdAsync(request.TaskId, cancellationToken);
        if (task is null || task.IsDeleted)
            return Result.Failure<TaskWorkLogSummaryDto>(CommonErrors.NotFound);

        var canAccess = await _projectAccessService.CanAccessAsync(task.ProjectId, ProjectAction.View, cancellationToken);
        if (!canAccess)
            return Result.Failure<TaskWorkLogSummaryDto>(CommonErrors.Forbidden);

        var project = await _projectRepository.GetByIdAsync(task.ProjectId, cancellationToken);
        var workLogs = await _workLogRepository.GetByTaskIdAsync(request.TaskId, cancellationToken);
        var currentUserId = _currentUser.UserId;
        bool isManager = project != null && currentUserId.HasValue &&
                         (project.ManagerId == currentUserId.Value ||
                          await _projectAccessService.IsProjectManagerAsync(project.Id, currentUserId.Value, cancellationToken));
        bool isAdmin = _currentUser.IsAdmin;

        var userIds = workLogs.Select(w => w.EmployeeId).Distinct().ToList();
        var users = await _userRepository.GetByIdsAsync(userIds, cancellationToken);
        var userDict = users.ToDictionary(u => u.Id, u => u.FullName ?? u.Username.Value);

        var dtos = workLogs.Select(w => new WorkLogDto(
            w.Id,
            w.TaskId,
            w.EmployeeId,
            userDict.GetValueOrDefault(w.EmployeeId, "Thành viên"),
            w.StartTime,
            w.EndTime,
            w.Hours,
            w.Description,
            w.CreatedAt,
            CanEdit: (currentUserId.HasValue && w.EmployeeId == currentUserId.Value) || isManager || isAdmin
        )).ToList();

        decimal totalHours = workLogs.Sum(w => w.Hours);

        return Result.Success(new TaskWorkLogSummaryDto(
            task.Id,
            totalHours,
            task.EstimateHour,
            dtos
        ));
    }
}
