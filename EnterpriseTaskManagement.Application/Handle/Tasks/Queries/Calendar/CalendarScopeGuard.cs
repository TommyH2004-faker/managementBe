using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Domain.Common.Results.Errors;
using EnterpriseTaskManagement.Domain.Enums;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;

namespace EnterpriseTaskManagement.Application.Handle.Tasks.Queries.Calendar;

internal static class CalendarScopeGuard
{
    public static readonly Error ForbiddenAssigneeError = new(
        "Calendar.ForbiddenAssignee",
        "Nhân viên không được phép lọc lịch công việc theo người nhận khác.",
        ErrorType.Forbidden);

    public static readonly Error ForbiddenScopeError = new(
        "Calendar.ForbiddenScope",
        "Nhân viên không được phép truy cập phạm vi toàn hệ thống.",
        ErrorType.Forbidden);

    public static readonly Error ForbiddenWorkloadError = new(
        "Calendar.ForbiddenWorkload",
        "Chỉ Quản trị viên (Admin) mới có quyền xem tải công việc theo thành viên.",
        ErrorType.Forbidden);

    public static async Task<Result<(Guid CurrentUserId, CalendarFilterOptions Options)>> ResolveAndValidateAsync(
        ICurrentUser currentUser,
        ICalendarRepository calendarRepository,
        string? requestedScope,
        bool? legacyOnlyMine,
        Guid? projectId,
        Guid? assigneeId,
        Domain.Enums.TaskManagementEnum.TaskStatus? status,
        TaskPriority? priority,
        bool includeCreatedByMe,
        bool unassignedOnly,
        CancellationToken cancellationToken,
        bool overdueOnly = false)
    {
        var currentUserId = currentUser.UserId;
        if (!currentUserId.HasValue || currentUserId.Value == Guid.Empty)
            return Result.Failure<(Guid, CalendarFilterOptions)>(CommonErrors.Unauthorized);

        var isAdmin = currentUser.IsAdmin;
        var normalizedScope = (requestedScope ?? string.Empty).Trim().ToLowerInvariant();

        if (!isAdmin)
        {
            if (normalizedScope == "all")
                return Result.Failure<(Guid, CalendarFilterOptions)>(ForbiddenScopeError);

            if (assigneeId.HasValue && assigneeId.Value != Guid.Empty)
            {
                var selfCandidateIds = await calendarRepository.ResolveUserAndEmployeeIdsAsync(
                    currentUserId.Value,
                    cancellationToken);

                if (!selfCandidateIds.Contains(assigneeId.Value))
                    return Result.Failure<(Guid, CalendarFilterOptions)>(ForbiddenAssigneeError);
            }

            string effectiveEmployeeScope;
            if (legacyOnlyMine == true)
            {
                effectiveEmployeeScope = "mine";
            }
            else if (normalizedScope == "project")
            {
                effectiveEmployeeScope = "project";
            }
            else
            {
                effectiveEmployeeScope = "mine";
            }

            return Result.Success((
                currentUserId.Value,
                new CalendarFilterOptions(
                    Scope: effectiveEmployeeScope,
                    ProjectId: projectId,
                    AssigneeId: assigneeId,
                    Status: status,
                    Priority: priority,
                    IncludeCreatedByMe: includeCreatedByMe,
                    UnassignedOnly: unassignedOnly,
                    IsAdmin: false,
                    OverdueOnly: overdueOnly)));
        }

        // Admin: mặc định scope = "all", vẫn hỗ trợ scope = "mine" hoặc onlyMine = true nếu Admin tự lọc việc của mình
        var effectiveAdminScope = (legacyOnlyMine == true || normalizedScope == "mine")
            ? "mine"
            : "all";

        return Result.Success((
            currentUserId.Value,
            new CalendarFilterOptions(
                Scope: effectiveAdminScope,
                ProjectId: projectId,
                AssigneeId: assigneeId,
                Status: status,
                Priority: priority,
                IncludeCreatedByMe: includeCreatedByMe,
                UnassignedOnly: unassignedOnly,
                IsAdmin: true,
                OverdueOnly: overdueOnly)));
    }
}
