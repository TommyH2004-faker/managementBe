using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using DomainTaskStatus = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;

public sealed class CalendarRepository : ICalendarRepository
{
    private const int DailyOverloadThreshold = 4;

    private readonly ApplicationDbContext _db;
    private readonly IProjectAccessService _projectAccessService;

    private sealed record ProjectSnapshot(
        Guid Id,
        string Name,
        Guid ManagerId,
        ProjectStatus Status);

    public CalendarRepository(ApplicationDbContext db, IProjectAccessService projectAccessService)
    {
        _db = db;
        _projectAccessService = projectAccessService;
    }

    public async Task<IReadOnlyList<Guid>> ResolveUserAndEmployeeIdsAsync(
        Guid userOrEmployeeId,
        CancellationToken cancellationToken = default)
    {
        if (userOrEmployeeId == Guid.Empty)
            return Array.Empty<Guid>();

        var ids = new HashSet<Guid> { userOrEmployeeId };

        var profileIds = await _db.EmployeeProfiles
            .AsNoTracking()
            .Where(e => !e.IsDeleted && (e.UserId == userOrEmployeeId || e.Id == userOrEmployeeId))
            .Select(e => new { e.Id, e.UserId })
            .ToListAsync(cancellationToken);

        foreach (var p in profileIds)
        {
            if (p.Id != Guid.Empty) ids.Add(p.Id);
            if (p.UserId != Guid.Empty) ids.Add(p.UserId);
        }

        return ids.ToList();
    }

    public async Task<CalendarMetaDto> GetMetaAsync(
        Guid currentUserId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        var allowedProjects = await GetAllowedProjectsAsync(null, cancellationToken);
        return BuildMeta(isAdmin, allowedProjects.Values);
    }

    public async Task<IReadOnlyList<CalendarTaskDto>> GetCalendarTasksAsync(
        DateTime startDate,
        DateTime endDate,
        Guid? projectId,
        bool onlyMine,
        Guid currentUserId,
        CancellationToken cancellationToken = default,
        bool includeCreatedByMe = false,
        CalendarFilterOptions? filterOptions = null)
    {
        // Chuẩn hóa theo phần ngày (YYYY-MM-DD), dùng khoảng nửa mở [startDayUtc, endExclusiveUtc)
        var startDayUtc = DateTime.SpecifyKind(startDate.Date, DateTimeKind.Utc);
        var endInclusiveUtc = DateTime.SpecifyKind(endDate.Date, DateTimeKind.Utc);
        var endExclusiveUtc = DateTime.SpecifyKind(endDate.Date.AddDays(1), DateTimeKind.Utc);

        var effectiveProjectId = filterOptions?.ProjectId ?? projectId;
        var allowedProjects = await GetAllowedProjectsAsync(effectiveProjectId, cancellationToken);
        if (allowedProjects.Count == 0)
            return Array.Empty<CalendarTaskDto>();

        var allowedProjectIds = allowedProjects.Keys.ToList();
        var currentCandidateIds = await ResolveUserAndEmployeeIdsAsync(currentUserId, cancellationToken);
        var isOverdueOnly = filterOptions?.OverdueOnly == true;

        IQueryable<TaskItem> tasksQuery;
        if (isOverdueOnly)
        {
            var todayUtc = EnterpriseTaskManagement.Domain.Common.VietnamTime.GetTodayUtc();
            tasksQuery = _db.TaskItems
                .AsNoTracking()
                .Where(t =>
                    allowedProjectIds.Contains(t.ProjectId) &&
                    !t.IsDeleted &&
                    !t.IsArchived &&
                    t.Status != DomainTaskStatus.Done &&
                    t.DueDate.HasValue &&
                    t.DueDate.Value < todayUtc);
        }
        else
        {
            tasksQuery = _db.TaskItems
                .AsNoTracking()
                .Where(t =>
                    allowedProjectIds.Contains(t.ProjectId) &&
                    !t.IsDeleted &&
                    !t.IsArchived &&
                    (t.StartDate.HasValue || t.DueDate.HasValue) &&
                    (t.StartDate ?? t.DueDate)!.Value < endExclusiveUtc &&
                    (t.DueDate ?? t.StartDate)!.Value >= startDayUtc);
        }

        // Khi OverdueOnly = true, bỏ qua Status, Priority, UnassignedOnly để khớp 100% với summary.overdue
        var effectiveFilterOptions = isOverdueOnly && filterOptions is not null
            ? filterOptions with
            {
                Status = null,
                Priority = null,
                UnassignedOnly = false
            }
            : filterOptions;

        tasksQuery = await ApplyCommonTaskFiltersAsync(
            tasksQuery,
            onlyMine,
            includeCreatedByMe,
            currentCandidateIds,
            effectiveFilterOptions,
            cancellationToken);

        var tasks = await tasksQuery
            .OrderBy(t => t.StartDate ?? t.DueDate)
            .ThenByDescending(t => t.Priority)
            .ToListAsync(cancellationToken);

        return await MapTasksToDtosAsync(
            tasks,
            allowedProjects,
            currentCandidateIds,
            filterOptions?.IsAdmin ?? false,
            isOverdueOnly ? null : startDayUtc,
            isOverdueOnly ? null : endInclusiveUtc,
            cancellationToken);
    }

    public async Task<IReadOnlyList<CalendarTaskDto>> GetUnscheduledTasksAsync(
        Guid? projectId,
        bool onlyMine,
        Guid currentUserId,
        CancellationToken cancellationToken = default,
        bool includeCreatedByMe = false,
        CalendarFilterOptions? filterOptions = null)
    {
        var effectiveProjectId = filterOptions?.ProjectId ?? projectId;
        var allowedProjects = await GetAllowedProjectsAsync(effectiveProjectId, cancellationToken);
        if (allowedProjects.Count == 0)
            return Array.Empty<CalendarTaskDto>();

        var allowedProjectIds = allowedProjects.Keys.ToList();
        var currentCandidateIds = await ResolveUserAndEmployeeIdsAsync(currentUserId, cancellationToken);

        var tasksQuery = _db.TaskItems
            .AsNoTracking()
            .Where(t =>
                allowedProjectIds.Contains(t.ProjectId) &&
                !t.IsDeleted &&
                !t.IsArchived &&
                t.Status != DomainTaskStatus.Done &&
                !t.StartDate.HasValue &&
                !t.DueDate.HasValue);

        // Loại bỏ Status, Priority, UnassignedOnly để khớp 100% với summary.unscheduled
        var effectiveFilterOptions = filterOptions is not null
            ? filterOptions with
            {
                Status = null,
                Priority = null,
                UnassignedOnly = false
            }
            : null;

        tasksQuery = await ApplyCommonTaskFiltersAsync(
            tasksQuery,
            onlyMine,
            includeCreatedByMe,
            currentCandidateIds,
            effectiveFilterOptions,
            cancellationToken);

        var tasks = await tasksQuery
            .OrderByDescending(t => t.Priority)
            .ThenByDescending(t => t.CreatedAt)
            .ToListAsync(cancellationToken);

        return await MapTasksToDtosAsync(
            tasks,
            allowedProjects,
            currentCandidateIds,
            filterOptions?.IsAdmin ?? false,
            null,
            null,
            cancellationToken);
    }

    public async Task<CalendarSummaryDto> GetSummaryAsync(
        Guid currentUserId,
        CalendarFilterOptions filterOptions,
        CancellationToken cancellationToken = default)
    {
        var allowedProjects = await GetAllowedProjectsAsync(filterOptions.ProjectId, cancellationToken);
        var meta = BuildMeta(filterOptions.IsAdmin, allowedProjects.Values);

        if (allowedProjects.Count == 0)
        {
            return new CalendarSummaryDto(
                meta,
                Overdue: 0,
                Today: 0,
                ThisWeek: 0,
                Unscheduled: 0,
                Unassigned: filterOptions.IsAdmin ? 0 : null);
        }

        var allowedProjectIds = allowedProjects.Keys.ToList();
        var currentCandidateIds = await ResolveUserAndEmployeeIdsAsync(currentUserId, cancellationToken);

        var openTasksQuery = _db.TaskItems
            .AsNoTracking()
            .Where(t =>
                allowedProjectIds.Contains(t.ProjectId) &&
                !t.IsDeleted &&
                !t.IsArchived &&
                t.Status != DomainTaskStatus.Done);

        // Áp dụng scope (mine / project / all) + assigneeId nếu có, không lọc cứng theo status/unassigned để KPI luôn phản ánh tổng quan đúng phạm vi
        var scopedFilter = filterOptions with
        {
            Status = null,
            Priority = null,
            UnassignedOnly = false
        };

        openTasksQuery = await ApplyCommonTaskFiltersAsync(
            openTasksQuery,
            onlyMine: string.Equals(scopedFilter.Scope, "mine", StringComparison.OrdinalIgnoreCase),
            includeCreatedByMe: scopedFilter.IncludeCreatedByMe,
            currentCandidateIds,
            scopedFilter,
            cancellationToken);

        var todayUtc = EnterpriseTaskManagement.Domain.Common.VietnamTime.GetTodayUtc();
        var tomorrowUtc = todayUtc.AddDays(1);

        // Tuần bắt đầu từ Thứ Hai (DayOfWeek.Monday)
        var diffFromMonday = ((int)todayUtc.DayOfWeek + 6) % 7;
        var weekStartUtc = todayUtc.AddDays(-diffFromMonday);
        var weekEndExclusiveUtc = weekStartUtc.AddDays(7);

        var openTaskSnapshots = await openTasksQuery
            .Select(t => new
            {
                t.Id,
                t.StartDate,
                t.DueDate
            })
            .ToListAsync(cancellationToken);

        int overdue = 0;
        int today = 0;
        int thisWeek = 0;
        int unscheduled = 0;

        foreach (var t in openTaskSnapshots)
        {
            if (!t.StartDate.HasValue && !t.DueDate.HasValue)
            {
                unscheduled++;
                continue;
            }

            if (t.DueDate.HasValue && t.DueDate.Value.Date < todayUtc)
            {
                overdue++;
            }

            var effStart = (t.StartDate ?? t.DueDate)!.Value;
            var effEnd = (t.DueDate ?? t.StartDate)!.Value;

            if (effStart < tomorrowUtc && effEnd >= todayUtc)
            {
                today++;
            }

            if (effStart < weekEndExclusiveUtc && effEnd >= weekStartUtc)
            {
                thisWeek++;
            }
        }

        int? unassigned = null;
        if (filterOptions.IsAdmin)
        {
            if (openTaskSnapshots.Count == 0)
            {
                unassigned = 0;
            }
            else
            {
                var openIds = openTaskSnapshots.Select(x => x.Id).ToList();
                var assignedTaskIds = await _db.TaskAssignments
                    .AsNoTracking()
                    .Where(a => a.IsActive && openIds.Contains(a.TaskId))
                    .Select(a => a.TaskId)
                    .Distinct()
                    .ToListAsync(cancellationToken);

                var assignedSet = assignedTaskIds.ToHashSet();
                unassigned = openIds.Count(id => !assignedSet.Contains(id));
            }
        }

        return new CalendarSummaryDto(
            meta,
            Overdue: overdue,
            Today: today,
            ThisWeek: thisWeek,
            Unscheduled: unscheduled,
            Unassigned: unassigned);
    }

    public async Task<CalendarWorkloadResponseDto> GetWorkloadAsync(
        DateTime startDate,
        DateTime endDate,
        Guid currentUserId,
        CalendarFilterOptions filterOptions,
        CancellationToken cancellationToken = default)
    {
        var startDayUtc = DateTime.SpecifyKind(startDate.Date, DateTimeKind.Utc);
        var clampedEnd = endDate.Date < startDate.Date
            ? startDate.Date
            : (endDate.Date - startDate.Date).TotalDays > 62
                ? startDate.Date.AddDays(62)
                : endDate.Date;
        var endInclusiveUtc = DateTime.SpecifyKind(clampedEnd, DateTimeKind.Utc);

        var allowedProjects = await GetAllowedProjectsAsync(filterOptions.ProjectId, cancellationToken);
        var meta = BuildMeta(filterOptions.IsAdmin, allowedProjects.Values);

        if (allowedProjects.Count == 0)
        {
            return new CalendarWorkloadResponseDto(meta, Array.Empty<CalendarMemberWorkloadDto>());
        }

        var tasksInWindow = await GetCalendarTasksAsync(
            startDayUtc,
            endInclusiveUtc,
            filterOptions.ProjectId,
            onlyMine: false,
            currentUserId,
            cancellationToken,
            includeCreatedByMe: false,
            filterOptions: filterOptions with { Scope = "all" });

        // Thu thập danh sách thành viên trong các dự án đang lọc + những người được giao việc trong kỳ
        var allowedProjectIds = allowedProjects.Keys.ToList();
        var projectMemberIds = await _db.ProjectMembers
            .AsNoTracking()
            .Where(pm => allowedProjectIds.Contains(pm.ProjectId) && pm.IsActive)
            .Select(pm => pm.EmployeeId)
            .Distinct()
            .ToListAsync(cancellationToken);

        foreach (var p in allowedProjects.Values)
        {
            if (p.ManagerId != Guid.Empty)
                projectMemberIds.Add(p.ManagerId);
        }

        // Chỉ giữ thành viên đang hoạt động (Active ProjectMembers + PM) cho danh sách lọc / workload
        var distinctRawMemberIds = projectMemberIds.Distinct().ToList();
        var directory = await ResolveAssigneeDirectoryAsync(distinctRawMemberIds, cancellationToken);

        // Nhóm canonical theo EmployeeProfile.Id (hoặc UserId nếu chưa có profile) để không bị trùng 2 dòng cho 1 nhân sự
        var canonicalMembers = new Dictionary<Guid, (string Name, string? Avatar, HashSet<Guid> MatchIds)>();

        foreach (var rawId in distinctRawMemberIds)
        {
            if (!directory.TryGetValue(rawId, out var info))
                continue;

            if (!canonicalMembers.TryGetValue(info.CanonicalId, out var entry))
            {
                entry = (info.Name, info.Avatar, new HashSet<Guid> { info.CanonicalId, rawId });
                canonicalMembers[info.CanonicalId] = entry;
            }
            else
            {
                entry.MatchIds.Add(rawId);
            }
        }

        var dayList = new List<DateTime>();
        for (var d = startDayUtc; d <= endInclusiveUtc; d = d.AddDays(1))
        {
            dayList.Add(d);
        }

        var rows = new List<CalendarMemberWorkloadDto>();

        // 1. Dòng "Chưa có người nhận" lên đầu để Admin dễ phát hiện việc rơi rớt
        var unassignedTasks = tasksInWindow.Where(t => t.Assignees.Count == 0).ToList();
        rows.Add(BuildWorkloadRow(
            memberId: null,
            memberName: "Chưa có người nhận",
            avatar: null,
            isUnassignedBucket: true,
            memberTasks: unassignedTasks,
            dayList: dayList));

        // 2. Dòng từng thành viên (sắp xếp người nhiều việc mở lên trước)
        var memberRows = canonicalMembers
            .Select(kvp =>
            {
                var matchIds = kvp.Value.MatchIds;
                var mTasks = tasksInWindow
                    .Where(t => t.Assignees.Any(a => matchIds.Contains(a.Id)))
                    .ToList();

                return BuildWorkloadRow(
                    memberId: kvp.Key,
                    memberName: kvp.Value.Name,
                    avatar: kvp.Value.Avatar,
                    isUnassignedBucket: false,
                    memberTasks: mTasks,
                    dayList: dayList);
            })
            .OrderByDescending(r => r.OverloadedDaysCount)
            .ThenByDescending(r => r.TotalOpenInPeriod)
            .ThenBy(r => r.MemberName)
            .ToList();

        rows.AddRange(memberRows);

        return new CalendarWorkloadResponseDto(meta, rows);
    }

    private static CalendarMemberWorkloadDto BuildWorkloadRow(
        Guid? memberId,
        string memberName,
        string? avatar,
        bool isUnassignedBucket,
        List<CalendarTaskDto> memberTasks,
        List<DateTime> dayList)
    {
        var days = new List<CalendarWorkloadDayDto>(dayList.Count);
        int overloadedDaysCount = 0;

        foreach (var day in dayList)
        {
            var dayTasks = memberTasks
                .Where(t => TaskCoversDay(t, day))
                .ToList();

            var openCount = dayTasks.Count(t => t.Status != DomainTaskStatus.Done);
            var overdueCount = dayTasks.Count(t => t.IsOverdue);
            var isOverloaded = isUnassignedBucket
                ? openCount > 0 && overdueCount > 0
                : openCount >= DailyOverloadThreshold;

            if (isOverloaded)
                overloadedDaysCount++;

            days.Add(new CalendarWorkloadDayDto(
                Date: day.ToString("yyyy-MM-dd"),
                TotalTasks: dayTasks.Count,
                OpenTasks: openCount,
                OverdueTasks: overdueCount,
                IsOverloaded: isOverloaded,
                Tasks: dayTasks));
        }

        var totalOpenInPeriod = memberTasks.Count(t => t.Status != DomainTaskStatus.Done);

        return new CalendarMemberWorkloadDto(
            MemberId: memberId,
            MemberName: memberName,
            Avatar: avatar,
            IsUnassignedBucket: isUnassignedBucket,
            TotalOpenInPeriod: totalOpenInPeriod,
            OverloadedDaysCount: overloadedDaysCount,
            Days: days);
    }

    private static bool TaskCoversDay(CalendarTaskDto task, DateTime dayUtc)
    {
        var rawStart = task.StartDate ?? task.DueDate;
        var rawEnd = task.DueDate ?? task.StartDate;
        if (!rawStart.HasValue || !rawEnd.HasValue)
            return false;

        var s = rawStart.Value.Date <= rawEnd.Value.Date ? rawStart.Value.Date : rawEnd.Value.Date;
        var e = rawStart.Value.Date <= rawEnd.Value.Date ? rawEnd.Value.Date : rawStart.Value.Date;
        return dayUtc.Date >= s && dayUtc.Date <= e;
    }

    private async Task<IQueryable<TaskItem>> ApplyCommonTaskFiltersAsync(
        IQueryable<TaskItem> query,
        bool onlyMine,
        bool includeCreatedByMe,
        IReadOnlyList<Guid> currentCandidateIds,
        CalendarFilterOptions? filterOptions,
        CancellationToken cancellationToken)
    {
        var effectiveOnlyMine = onlyMine ||
            (filterOptions != null && string.Equals(filterOptions.Scope, "mine", StringComparison.OrdinalIgnoreCase));

        var effectiveIncludeCreated = filterOptions?.IncludeCreatedByMe ?? includeCreatedByMe;

        if (effectiveOnlyMine)
        {
            query = ApplyOnlyMineFilter(query, currentCandidateIds, effectiveIncludeCreated);
        }

        if (filterOptions is null)
            return query;

        if (filterOptions.Status.HasValue)
        {
            var status = filterOptions.Status.Value;
            query = query.Where(t => t.Status == status);
        }

        if (filterOptions.Priority.HasValue)
        {
            var priority = filterOptions.Priority.Value;
            query = query.Where(t => t.Priority == priority);
        }

        if (filterOptions.UnassignedOnly)
        {
            query = query.Where(t => !_db.TaskAssignments.Any(a => a.TaskId == t.Id && a.IsActive));
        }
        else if (filterOptions.AssigneeId.HasValue && filterOptions.AssigneeId.Value != Guid.Empty)
        {
            var assigneeCandidates = await ResolveUserAndEmployeeIdsAsync(filterOptions.AssigneeId.Value, cancellationToken);
            query = query.Where(t =>
                _db.TaskAssignments.Any(a =>
                    a.TaskId == t.Id &&
                    a.IsActive &&
                    assigneeCandidates.Contains(a.EmployeeId)));
        }

        return query;
    }

    private async Task<IReadOnlyList<CalendarTaskDto>> MapTasksToDtosAsync(
        List<TaskItem> tasks,
        Dictionary<Guid, ProjectSnapshot> allowedProjects,
        IReadOnlyList<Guid> currentCandidateIds,
        bool isAdmin,
        DateTime? windowStartUtc,
        DateTime? windowEndInclusiveUtc,
        CancellationToken cancellationToken)
    {
        if (tasks.Count == 0)
            return Array.Empty<CalendarTaskDto>();

        var taskIds = tasks.Select(t => t.Id).ToList();
        var versionsByTask = await _db.TaskItems
            .AsNoTracking()
            .Where(t => taskIds.Contains(t.Id))
            .Select(t => new
            {
                t.Id,
                Version = EF.Property<uint>(t, "xmin")
            })
            .ToDictionaryAsync(
                x => x.Id,
                x => x.Version > 0 ? x.Version : 1u,
                cancellationToken);
        var rawAssignments = await _db.TaskAssignments
            .AsNoTracking()
            .Where(a => a.IsActive && taskIds.Contains(a.TaskId))
            .Select(a => new { a.TaskId, a.EmployeeId, a.AssignedBy })
            .ToListAsync(cancellationToken);

        var distinctEmployeeIds = rawAssignments.Select(a => a.EmployeeId).Distinct().ToList();
        var assigneeDirectory = await ResolveAssigneeDirectoryAsync(distinctEmployeeIds, cancellationToken);

        var assigneesByTask = new Dictionary<Guid, List<CalendarAssigneeDto>>();
        foreach (var assignment in rawAssignments)
        {
            if (!assigneesByTask.TryGetValue(assignment.TaskId, out var list))
            {
                list = new List<CalendarAssigneeDto>();
                assigneesByTask[assignment.TaskId] = list;
            }

            if (assigneeDirectory.TryGetValue(assignment.EmployeeId, out var info))
            {
                if (list.All(x => x.Id != info.CanonicalId))
                {
                    list.Add(new CalendarAssigneeDto(info.CanonicalId, info.Name, info.Avatar));
                }
            }
            else
            {
                if (list.All(x => x.Id != assignment.EmployeeId))
                {
                    list.Add(new CalendarAssigneeDto(assignment.EmployeeId, "Thành viên", null));
                }
            }
        }

        var candidateSet = currentCandidateIds.ToHashSet();
        var assignedToMeTaskIds = rawAssignments
            .Where(a => candidateSet.Contains(a.EmployeeId))
            .Select(a => a.TaskId)
            .ToHashSet();
        var hasOtherAssigneeTaskIds = rawAssignments
            .Where(a => !candidateSet.Contains(a.EmployeeId))
            .Select(a => a.TaskId)
            .ToHashSet();
        var assignedToOthersByMeTaskIds = rawAssignments
            .Where(a => !candidateSet.Contains(a.EmployeeId) && candidateSet.Contains(a.AssignedBy))
            .Select(a => a.TaskId)
            .ToHashSet();
        var managedProjectIds = new HashSet<Guid>();
        if (!isAdmin && currentCandidateIds.Count > 0)
        {
            var actorId = currentCandidateIds[0];
            foreach (var p in allowedProjects.Values)
            {
                if (candidateSet.Contains(p.ManagerId) ||
                    await _projectAccessService.IsProjectManagerAsync(p.Id, actorId, cancellationToken))
                {
                    managedProjectIds.Add(p.Id);
                }
            }
        }

        var todayUtc = EnterpriseTaskManagement.Domain.Common.VietnamTime.GetTodayUtc();

        return tasks.Select(t =>
        {
            var project = allowedProjects.GetValueOrDefault(t.ProjectId);
            var projectName = project?.Name ?? "Dự án";
            var projectEditable = project != null &&
                (project.Status == ProjectStatus.Planning || project.Status == ProjectStatus.Active);

            var isProjectManagerOrAdmin = isAdmin ||
                (project != null && (candidateSet.Contains(project.ManagerId) || managedProjectIds.Contains(project.Id)));

            var isCreatedByMe = candidateSet.Contains(t.ReporterId);
            var hasFieldAuthority = isProjectManagerOrAdmin || isCreatedByMe;

            var canEdit = projectEditable &&
                t.Status != DomainTaskStatus.Done &&
                hasFieldAuthority;

            // Chỉ Admin hoặc Quản lý dự án (PM) mới có quyền gửi thông báo nhắc việc trên lịch
            var canRemind = projectEditable &&
                t.Status != DomainTaskStatus.Done &&
                isProjectManagerOrAdmin;

            // Quá hạn theo phần ngày chuẩn hóa: chưa Done và hạn chót trước ngày hôm nay
            var isOverdue = t.Status != DomainTaskStatus.Done &&
                t.DueDate.HasValue &&
                t.DueDate.Value.Date < todayUtc;

            var spanType = ComputeSpanType(t.StartDate, t.DueDate, windowStartUtc, windowEndInclusiveUtc);
            var assignees = assigneesByTask.TryGetValue(t.Id, out var aList)
                ? (IReadOnlyList<CalendarAssigneeDto>)aList
                : Array.Empty<CalendarAssigneeDto>();
            var isAssignedToMe = assignedToMeTaskIds.Contains(t.Id) ||
                assignees.Any(a => candidateSet.Contains(a.Id));
            var hasOtherAssignee = hasOtherAssigneeTaskIds.Contains(t.Id) ||
                assignees.Any(a => !candidateSet.Contains(a.Id));
            var isDelegatedByMe = assignedToOthersByMeTaskIds.Contains(t.Id) ||
                (isCreatedByMe && hasOtherAssignee);

            return new CalendarTaskDto(
                Id: t.Id,
                Title: t.Title,
                Description: t.Description ?? string.Empty,
                ProjectId: t.ProjectId,
                ProjectName: projectName,
                BoardId: t.BoardId,
                ColumnId: t.ColumnId,
                StartDate: t.StartDate,
                DueDate: t.DueDate,
                Status: t.Status,
                Priority: t.Priority,
                IsOverdue: isOverdue,
                Progress: t.Progress,
                CreatedAt: t.CreatedAt,
                Assignees: assignees,
                SpanType: spanType,
                CanEdit: canEdit,
                CanRemind: canRemind,
                Version: versionsByTask.GetValueOrDefault(t.Id, 1u),
                IsAssignedToMe: isAssignedToMe,
                IsCreatedByMe: isCreatedByMe,
                IsDelegatedByMe: isDelegatedByMe);
        }).ToList();
    }

    private static string ComputeSpanType(
        DateTime? startDate,
        DateTime? dueDate,
        DateTime? windowStartUtc,
        DateTime? windowEndInclusiveUtc)
    {
        var rawStart = startDate ?? dueDate;
        var rawEnd = dueDate ?? startDate;
        if (!rawStart.HasValue || !rawEnd.HasValue)
            return "single";

        var s = rawStart.Value.Date <= rawEnd.Value.Date ? rawStart.Value.Date : rawEnd.Value.Date;
        var e = rawStart.Value.Date <= rawEnd.Value.Date ? rawEnd.Value.Date : rawStart.Value.Date;

        if (s == e)
            return "single";

        if (windowStartUtc.HasValue && windowEndInclusiveUtc.HasValue)
        {
            var startsBefore = s < windowStartUtc.Value.Date;
            var endsAfter = e > windowEndInclusiveUtc.Value.Date;
            if (startsBefore && endsAfter)
                return "middle";
            if (startsBefore)
                return "end";
            if (endsAfter)
                return "start";
        }

        return "start";
    }

    private static CalendarMetaDto BuildMeta(
        bool isAdmin,
        IEnumerable<ProjectSnapshot> allowedProjects)
    {
        var hasWritableProject = allowedProjects.Any(p =>
            p.Status == ProjectStatus.Planning || p.Status == ProjectStatus.Active);

        return new CalendarMetaDto(
            Role: isAdmin ? "Admin" : "Employee",
            DefaultView: isAdmin ? "month" : "week",
            DefaultScope: isAdmin ? "all" : "mine",
            CanCreate: isAdmin || hasWritableProject,
            CanDragReschedule: true,
            CanFilterByMember: isAdmin);
    }

    private async Task<Dictionary<Guid, ProjectSnapshot>> GetAllowedProjectsAsync(
        Guid? projectId,
        CancellationToken cancellationToken)
    {
        var scopedProjectsQuery = _projectAccessService
            .ApplyScope(_db.Projects.AsNoTracking())
            .Where(p => !p.IsDeleted && p.Status != ProjectStatus.Cancelled);

        if (projectId.HasValue && projectId.Value != Guid.Empty)
        {
            scopedProjectsQuery = scopedProjectsQuery.Where(p => p.Id == projectId.Value);
        }

        return await scopedProjectsQuery
            .Select(p => new ProjectSnapshot(p.Id, p.Name, p.ManagerId, p.Status))
            .ToDictionaryAsync(p => p.Id, p => p, cancellationToken);
    }

    private async Task<Dictionary<Guid, (Guid CanonicalId, string Name, string? Avatar)>> ResolveAssigneeDirectoryAsync(
        List<Guid> rawIds,
        CancellationToken cancellationToken)
    {
        var result = new Dictionary<Guid, (Guid CanonicalId, string Name, string? Avatar)>();
        if (rawIds.Count == 0)
            return result;

        var profiles = await _db.EmployeeProfiles
            .AsNoTracking()
            .Where(e => rawIds.Contains(e.Id) || rawIds.Contains(e.UserId))
            .Select(e => new
            {
                e.Id,
                e.UserId,
                e.FullName
            })
            .ToListAsync(cancellationToken);

        var userIdsToLoad = rawIds
            .Concat(profiles.Select(p => p.UserId))
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToList();

        var users = await _db.Users
            .AsNoTracking()
            .Where(u => userIdsToLoad.Contains(u.Id))
            .Select(u => new
            {
                u.Id,
                u.FirstName,
                u.LastName,
                u.AvatarUrl
            })
            .ToListAsync(cancellationToken);

        var userDict = users.ToDictionary(
            u => u.Id,
            u => (FullName: $"{u.FirstName} {u.LastName}".Trim(), u.AvatarUrl));

        foreach (var p in profiles)
        {
            userDict.TryGetValue(p.UserId, out var uInfo);
            var displayName = !string.IsNullOrWhiteSpace(p.FullName)
                ? p.FullName
                : (!string.IsNullOrWhiteSpace(uInfo.FullName) ? uInfo.FullName : "Nhân viên");

            result[p.Id] = (p.Id, displayName, uInfo.AvatarUrl);
            if (p.UserId != Guid.Empty && !result.ContainsKey(p.UserId))
            {
                result[p.UserId] = (p.Id, displayName, uInfo.AvatarUrl);
            }
        }

        foreach (var rawId in rawIds)
        {
            if (result.ContainsKey(rawId))
                continue;

            if (userDict.TryGetValue(rawId, out var uInfo))
            {
                var displayName = !string.IsNullOrWhiteSpace(uInfo.FullName) ? uInfo.FullName : "Thành viên";
                result[rawId] = (rawId, displayName, uInfo.AvatarUrl);
            }
        }

        return result;
    }

    private IQueryable<TaskItem> ApplyOnlyMineFilter(
        IQueryable<TaskItem> query,
        IReadOnlyList<Guid> candidateIds,
        bool includeCreatedByMe)
    {
        if (includeCreatedByMe)
        {
            return query.Where(t =>
                _db.TaskAssignments.Any(a =>
                    a.TaskId == t.Id &&
                    a.IsActive &&
                    candidateIds.Contains(a.EmployeeId)) ||
                candidateIds.Contains(t.ReporterId));
        }

        return query.Where(t =>
            _db.TaskAssignments.Any(a =>
                a.TaskId == t.Id &&
                a.IsActive &&
                candidateIds.Contains(a.EmployeeId)));
    }
}
