using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.PaginationPage;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;

public sealed class TaskItemRepository : ITaskItemRepository
{
    private readonly ApplicationDbContext _db;
    private readonly IProjectAccessService _projectAccess;

    public TaskItemRepository(
        ApplicationDbContext db,
        IProjectAccessService projectAccess)
    {
        _db = db;
        _projectAccess = projectAccess;
    }

    public async Task AddAsync(
        TaskItem task,
        CancellationToken cancellationToken = default)
    {
        await _db.TaskItems.AddAsync(
            task,
            cancellationToken);
    }

    public void SetOriginalVersion(TaskItem task, uint expectedVersion)
    {
        if (task is null || expectedVersion == 0)
            return;

        _db.Entry(task).Property<uint>("xmin").OriginalValue = expectedVersion;
    }

    public uint GetCurrentVersion(TaskItem task)
    {
        if (task is null)
            return 0;

        return _db.Entry(task).Property<uint>("xmin").CurrentValue;
    }

    public Task<TaskItem?> GetByIdAsync(
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        return _db.TaskItems
            .Include(x => x.Assignees)
            .Include(x => x.TaskLabels)
            .FirstOrDefaultAsync(
                x =>
                    x.Id == taskId &&
                    !x.IsDeleted,
                cancellationToken);
    }

    public Task<bool> ExistsAsync(
        Guid taskId,
        CancellationToken cancellationToken = default)
    {
        return _db.TaskItems
            .AnyAsync(
                x =>
                    x.Id == taskId &&
                    !x.IsDeleted,
                cancellationToken);
    }

    public async Task<IReadOnlyList<TaskItem>> GetByBoardIdAsync(
        Guid boardId,
        CancellationToken cancellationToken = default)
    {
        return await _db.TaskItems
            .AsNoTracking()
            .Where(x =>
                x.BoardId == boardId &&
                !x.IsArchived &&
                !x.IsDeleted)
            .OrderBy(x => x.ColumnId)
            .ThenBy(x => x.Position)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TaskItem>> GetByColumnIdAsync(
        Guid columnId,
        CancellationToken cancellationToken = default)
    {
        return await _db.TaskItems
            .Where(x =>
                x.ColumnId == columnId &&
                !x.IsArchived &&
                !x.IsDeleted)
            .OrderBy(x => x.Position)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> GetNextPositionAsync(
        Guid columnId,
        CancellationToken cancellationToken = default)
    {
        var maxPosition = await _db.TaskItems
            .Where(x =>
                x.ColumnId == columnId &&
                !x.IsArchived &&
                !x.IsDeleted)
            .Select(x => (int?)x.Position)
            .MaxAsync(cancellationToken);

        return (maxPosition ?? -1) + 1;
    }
    public  Task DeleteAsync(
    TaskItem task,
    CancellationToken cancellationToken = default)
{
       _db.TaskItems.Update(task);

    return Task.CompletedTask;
}
        public async Task<TaskItem?> ReorderAsync(
        Guid columnId,
        Guid taskId,
        int position,
        Domain.Enums.TaskManagementEnum.TaskStatus newStatus,
        CancellationToken cancellationToken = default)
    {
        if (columnId == Guid.Empty ||
            taskId == Guid.Empty ||
            position < 0)
        {
            return null;
        }

        var task = await _db.TaskItems
            .FirstOrDefaultAsync(
                x =>
                    x.Id == taskId &&
                    !x.IsArchived &&
                    !x.IsDeleted,
                cancellationToken);

        if (task is null)
        {
            return null;
        }

        var sourceColumnId = task.ColumnId;

        // =========================================================
        // MOVE TRONG CÙNG COLUMN
        // =========================================================
        if (sourceColumnId == columnId)
        {
            var tasks = await _db.TaskItems
                .Where(x =>
                    x.ColumnId == columnId &&
                    !x.IsArchived &&
                    !x.IsDeleted)
                .OrderBy(x => x.Position)
                .ToListAsync(cancellationToken);

            // Loại task đang kéo ra khỏi danh sách
            tasks.Remove(task);

            // Không cho position vượt quá vị trí cuối cùng
            var reorderPosition = Math.Min(
                position,
                tasks.Count);

            // Chèn task vào vị trí mới
            tasks.Insert(
                reorderPosition,
                task);

            // Đánh lại toàn bộ position (chỉ gọi SetPosition khi vị trí thực sự đổi để tránh tăng xmin thừa)
            for (var index = 0; index < tasks.Count; index++)
            {
                if (tasks[index].Position != index)
                    tasks[index].SetPosition(index);
            }

            return task;
        }

        // =========================================================
        // MOVE SANG COLUMN KHÁC
        // =========================================================

        var sourceTasks = await _db.TaskItems
            .Where(x =>
                x.ColumnId == sourceColumnId &&
                x.Id != taskId &&
                !x.IsArchived &&
                !x.IsDeleted)
            .OrderBy(x => x.Position)
            .ToListAsync(cancellationToken);

        var destinationTasks = await _db.TaskItems
            .Where(x =>
                x.ColumnId == columnId &&
                !x.IsArchived &&
                !x.IsDeleted)
            .OrderBy(x => x.Position)
            .ToListAsync(cancellationToken);

        // =========================================================
        // 1. Đánh lại position ở SOURCE COLUMN
        // =========================================================

        for (var index = 0; index < sourceTasks.Count; index++)
        {
            if (sourceTasks[index].Position != index)
                sourceTasks[index].SetPosition(index);
        }

        // =========================================================
        // 2. Xác định position ở DESTINATION COLUMN
        // =========================================================

        var newPosition = Math.Min(
            position,
            destinationTasks.Count);

        // =========================================================
        // 3. Chèn task vào destination
        // =========================================================

        destinationTasks.Insert(
            newPosition,
            task);

        // =========================================================
        // 4. Đổi column + position + status (đã được ánh xạ bắt buộc qua TaskStatusMapper)
        // =========================================================

        var moveResult = task.MoveToColumn(
            columnId,
            newPosition,
            newStatus);

        if (moveResult.IsFailure)
        {
            return null;
        }

        // =========================================================
        // 5. Đánh lại position destination
        // =========================================================

        for (var index = 0; index < destinationTasks.Count; index++)
        {
            if (destinationTasks[index].Position != index)
                destinationTasks[index].SetPosition(index);
        }

        return task;
    }
        public async Task<PagedList<TaskCard>> GetAllTasksAsync(
    int page,
    int pageSize,
    string? search,
    string? status,
    Guid? projectId,
    Guid? assigneeId,
    string sortBy,
    string sortDirection,
    CancellationToken cancellationToken = default)
{
    // =========================================================
    // 1. NORMALIZE PAGINATION
    // =========================================================

    page = page < 1 ? 1 : page;
    pageSize = pageSize < 1 ? 12 : pageSize;
    pageSize = pageSize > 100 ? 100 : pageSize;


    // =========================================================
    // 2. BASE QUERY
    // =========================================================

    // Data Scoping: Admin thấy toàn bộ; nhân viên chỉ thấy công việc
    // thuộc các dự án mình quản lý hoặc là thành viên.
    var scopedProjectIds = _projectAccess
        .ApplyScope(_db.Projects)
        .Select(project => project.Id);

    var query = _db.TaskItems
        .AsNoTracking()
        .Where(t => !t.IsDeleted && scopedProjectIds.Contains(t.ProjectId))
        .AsQueryable();


    // =========================================================
    // 3. SEARCH
    // =========================================================

    if (!string.IsNullOrWhiteSpace(search))
    {
        search = search.Trim();

        query = query.Where(t =>
            t.Title.Contains(search) ||
            (t.Description != null &&
             t.Description.Contains(search)));
    }


    // =========================================================
    // 4. FILTER PROJECT
    // =========================================================

    if (projectId.HasValue)
    {
        query = query.Where(t =>
            t.ProjectId == projectId.Value);
    }


    // =========================================================
    // 5. FILTER STATUS
    // =========================================================

    if (!string.IsNullOrWhiteSpace(status))
    {
        if (string.Equals(status.Trim(), "Overdue", StringComparison.OrdinalIgnoreCase))
        {
            var startOfTodayUtc = EnterpriseTaskManagement.Domain.Common.VietnamTime.GetTodayUtc();
            var doneValue = (int)EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus.Done;
            query = query.Where(t =>
                (int)t.Status != doneValue &&
                t.DueDate.HasValue &&
                t.DueDate.Value < startOfTodayUtc);
        }
        else if (Enum.TryParse<
            EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus>(
                status,
                true,
                out var parsedStatus))
        {
            // So sánh underlying int để tránh xung đột
            // giữa các type TaskStatus khác nhau.
            var statusValue = (int)parsedStatus;

            query = query.Where(t =>
                (int)t.Status == statusValue);
        }
    }


    // =========================================================
    // 6. FILTER ASSIGNEE
    // =========================================================

    if (assigneeId.HasValue)
    {
        var aid = assigneeId.Value;
        query = query.Where(t =>
            _db.TaskAssignments.Any(a =>
                a.TaskId == t.Id &&
                a.IsActive &&
                (a.EmployeeId == aid ||
                 _db.EmployeeProfiles.Any(ep =>
                     (ep.Id == aid || ep.UserId == aid) &&
                     (a.EmployeeId == ep.UserId || a.EmployeeId == ep.Id)))));
    }


    // =========================================================
    // 7. TOTAL COUNT
    // =========================================================

    var totalCount = await query.CountAsync(
        cancellationToken);


    // =========================================================
    // 8. SORT
    // =========================================================

    var descending =
        string.Equals(
            sortDirection,
            "desc",
            StringComparison.OrdinalIgnoreCase);

    query = sortBy.ToLowerInvariant() switch
    {
        "title" => descending
            ? query.OrderByDescending(t => t.Title)
            : query.OrderBy(t => t.Title),

        "priority" => descending
            ? query.OrderByDescending(t => t.Priority)
            : query.OrderBy(t => t.Priority),

        "status" => descending
            ? query.OrderByDescending(t => t.Status)
            : query.OrderBy(t => t.Status),

        "position" => descending
            ? query.OrderByDescending(t => t.Position)
            : query.OrderBy(t => t.Position),

        "progress" => descending
            ? query.OrderByDescending(t => t.Progress)
            : query.OrderBy(t => t.Progress),

        "duedate" => descending
            ? query.OrderByDescending(t => t.DueDate)
            : query.OrderBy(t => t.DueDate),

        "startdate" => descending
            ? query.OrderByDescending(t => t.StartDate)
            : query.OrderBy(t => t.StartDate),

        _ => descending
            ? query.OrderByDescending(t => t.CreatedAt)
            : query.OrderBy(t => t.CreatedAt)
    };


    // =========================================================
    // 9. PAGINATION
    // =========================================================

    var tasks = await query
        .Skip((page - 1) * pageSize)
        .Take(pageSize)
        .ToListAsync(cancellationToken);


    // Không có task
    if (tasks.Count == 0)
    {
        return PagedList<TaskCard>.Create(
            new List<TaskCard>(),
            page,
            pageSize,
            totalCount);
    }


    // =========================================================
    // 10. TASK IDS
    // =========================================================

    var taskIds = tasks
        .Select(t => t.Id)
        .ToList();


    // =========================================================
    // 11. ASSIGNMENTS
    // =========================================================

    var assignments = await _db.TaskAssignments
        .AsNoTracking()
        .Where(a =>
            taskIds.Contains(a.TaskId) &&
            a.IsActive)
        .Select(a => new
        {
            a.TaskId,
            a.EmployeeId
        })
        .ToListAsync(cancellationToken);


    // =========================================================
    // 12. EMPLOYEE IDS
    // =========================================================

    var employeeIds = assignments
        .Select(a => a.EmployeeId)
        .Concat(tasks.Select(t => t.ReporterId))
        .Distinct()
        .ToList();


    // =========================================================
    // 13. EMPLOYEE PROFILES
    // =========================================================

    var employees = await _db.EmployeeProfiles
        .AsNoTracking()
        .Where(e => employeeIds.Contains(e.UserId) || employeeIds.Contains(e.Id))
        .Select(e => new
        {
            e.Id,
            e.UserId,
            e.FullName,
        })
        .ToListAsync(cancellationToken);

    var taskProjectIds = tasks.Select(t => t.ProjectId).Distinct().ToList();
    var projectManagersByProject = await _db.Projects
        .AsNoTracking()
        .Where(p => taskProjectIds.Contains(p.Id))
        .ToDictionaryAsync(p => p.Id, p => p.ManagerId, cancellationToken);

    var activeMembersRaw = await _db.ProjectMembers
        .AsNoTracking()
        .Where(pm => taskProjectIds.Contains(pm.ProjectId) && pm.IsActive)
        .Select(pm => new { pm.ProjectId, pm.EmployeeId })
        .ToListAsync(cancellationToken);

    var usernames = await _db.Users
        .AsNoTracking()
        .Where(u => employeeIds.Contains(u.Id))
        .Select(u => new
        {
            u.Id,
            Username = u.Username.Value
        })
        .ToDictionaryAsync(
            x => x.Id,
            x => x.Username,
            cancellationToken);


    // =========================================================
    // 14. LABELS
    // =========================================================

    var taskLabels = await _db.TaskLabels
        .AsNoTracking()
        .Where(x => taskIds.Contains(x.TaskId) && x.IsActive)
        .Select(x => new
        {
            x.TaskId,
            x.LabelId
        })
        .ToListAsync(cancellationToken);


    // =========================================================
    // 15. LABEL IDS
    // =========================================================

    var labelIds = taskLabels
        .Select(x => x.LabelId)
        .Distinct()
        .ToList();


    // =========================================================
    // 16. LABEL INFORMATION
    // =========================================================

    var labels = await _db.Labels
        .AsNoTracking()
        .Where(l => labelIds.Contains(l.Id) && !l.IsDeleted)
        .Select(l => new
        {
            l.Id,
            l.Name,
            l.Color
        })
        .ToListAsync(cancellationToken);


    // =========================================================
    // 17. COMMENT COUNT
    // =========================================================

    var commentCounts = await _db.TaskComments
        .AsNoTracking()
        .Where(c => taskIds.Contains(c.TaskId))
        .GroupBy(c => c.TaskId)
        .Select(g => new
        {
            TaskId = g.Key,
            Count = g.Count()
        })
        .ToDictionaryAsync(
            x => x.TaskId,
            x => x.Count,
            cancellationToken);


    // =========================================================
    // 18. ATTACHMENT COUNT
    // =========================================================

    var attachmentCounts = await _db.TaskAttachments
        .AsNoTracking()
        .Where(a => taskIds.Contains(a.TaskId))
        .GroupBy(a => a.TaskId)
        .Select(g => new
        {
            TaskId = g.Key,
            Count = g.Count()
        })
        .ToDictionaryAsync(
            x => x.TaskId,
            x => x.Count,
            cancellationToken);


    // =========================================================
    // 19. LOOKUP EMPLOYEE
    // =========================================================

    var employeeLookup = new Dictionary<Guid, string>();
    var pairedIdLookup = new Dictionary<Guid, HashSet<Guid>>();
    foreach (var e in employees)
    {
        var name = e.FullName ?? string.Empty;
        if (e.UserId != Guid.Empty) employeeLookup[e.UserId] = name;
        if (e.Id != Guid.Empty) employeeLookup[e.Id] = name;

        var pair = new HashSet<Guid>();
        if (e.UserId != Guid.Empty) pair.Add(e.UserId);
        if (e.Id != Guid.Empty) pair.Add(e.Id);
        if (e.UserId != Guid.Empty) pairedIdLookup[e.UserId] = pair;
        if (e.Id != Guid.Empty) pairedIdLookup[e.Id] = pair;
    }

    var activeParticipantIdsByProject = new Dictionary<Guid, HashSet<Guid>>();
    foreach (var pid in taskProjectIds)
    {
        var activeSet = new HashSet<Guid>();
        if (projectManagersByProject.TryGetValue(pid, out var mgrId) && mgrId != Guid.Empty)
        {
            activeSet.Add(mgrId);
            if (pairedIdLookup.TryGetValue(mgrId, out var mgrPairs))
                foreach (var x in mgrPairs) activeSet.Add(x);
        }
        foreach (var m in activeMembersRaw.Where(x => x.ProjectId == pid))
        {
            activeSet.Add(m.EmployeeId);
            if (pairedIdLookup.TryGetValue(m.EmployeeId, out var memPairs))
                foreach (var x in memPairs) activeSet.Add(x);
        }
        activeParticipantIdsByProject[pid] = activeSet;
    }


    // =========================================================
    // 20. LOOKUP LABEL
    // =========================================================

    var labelLookup = labels
        .ToDictionary(
            x => x.Id,
            x => (x.Name, x.Color));


    // =========================================================
    // 21. BUILD TASK CARD
    // =========================================================

    var items = tasks
        .Select(task =>
        {
            // -------------------------
            // Assignees
            // -------------------------

            var activeSetForProject = activeParticipantIdsByProject.TryGetValue(task.ProjectId, out var pSet)
                ? pSet
                : null;

            var assigneeCards = assignments
                .Where(a => a.TaskId == task.Id)
                .Select(a =>
                {
                    var fullName = employeeLookup.TryGetValue(a.EmployeeId, out var empName)
                        ? empName
                        : usernames.TryGetValue(a.EmployeeId, out var uNameFallback)
                            ? uNameFallback
                            : string.Empty;

                    return new TaskAssigneeCard
                    {
                        Id = a.EmployeeId,
                        FullName = fullName,
                        Username = usernames.TryGetValue(
                            a.EmployeeId,
                            out var username)
                            ? username
                            : string.Empty,
                        IsFormerMember = activeSetForProject is not null && !activeSetForProject.Contains(a.EmployeeId)
                    };
                })
                .ToList();


            // -------------------------
            // Labels
            // -------------------------

            var labelCards = taskLabels
                .Where(x => x.TaskId == task.Id)
                .Where(x => labelLookup.ContainsKey(x.LabelId))
                .Select(x =>
                {
                    var info = labelLookup[x.LabelId];
                    return new TaskLabelCard
                    {
                        Id = x.LabelId,
                        Name = info.Name,
                        Color = info.Color
                    };
                })
                .ToList();


            // -------------------------
            // TaskCard
            // -------------------------

            return new TaskCard
            {
                Id = task.Id,

                ProjectId = task.ProjectId,

                BoardId = task.BoardId,

                ColumnId = task.ColumnId,

                Title = task.Title,

                Description =
                    task.Description ?? string.Empty,

                TaskType =
                    task.TaskType.ToString(),

                Priority =
                    task.Priority.ToString(),

                Status =
                    task.Status.ToString(),

                Position = task.Position,

                Progress = task.Progress,

                StoryPoint = task.StoryPoint,

                EstimateHour = task.EstimateHour,

                StartDate = task.StartDate,

                DueDate = task.DueDate,

                ReporterId = task.ReporterId,

                ReporterName = employeeLookup.TryGetValue(
                    task.ReporterId,
                    out var reporterName)
                    ? reporterName
                    : string.Empty,

                IsArchived = task.IsArchived,

                CreatedAt = task.CreatedAt,

                Assignees = assigneeCards,

                Labels = labelCards,

                CommentCount =
                    commentCounts.TryGetValue(
                        task.Id,
                        out var commentCount)
                        ? commentCount
                        : 0,

                AttachmentCount =
                    attachmentCounts.TryGetValue(
                        task.Id,
                        out var attachmentCount)
                        ? attachmentCount
                        : 0
            };
        })
        .ToList();


    // =========================================================
    // 22. RETURN
    // =========================================================

    return PagedList<TaskCard>.Create(
        items,
        page,
        pageSize,
        totalCount);
}

    public async Task<int> CountTasksExceedingEndDateAsync(
        Guid projectId,
        DateTime endDate,
        CancellationToken cancellationToken = default)
    {
        return await _db.TaskItems
            .Where(t => t.ProjectId == projectId &&
                        !t.IsDeleted &&
                        !t.IsArchived &&
                        ((t.DueDate.HasValue && t.DueDate.Value.Date > endDate.Date) ||
                         (t.StartDate.HasValue && t.StartDate.Value.Date > endDate.Date)) &&
                        t.Status != Domain.Enums.TaskManagementEnum.TaskStatus.Done)
            .CountAsync(cancellationToken);
    }

    public async Task<int> CountTasksBeforeStartDateAsync(
        Guid projectId,
        DateTime startDate,
        CancellationToken cancellationToken = default)
    {
        return await _db.TaskItems
            .Where(t => t.ProjectId == projectId &&
                        !t.IsDeleted &&
                        !t.IsArchived &&
                        ((t.StartDate.HasValue && t.StartDate.Value.Date < startDate.Date) ||
                         (t.DueDate.HasValue && t.DueDate.Value.Date < startDate.Date)) &&
                        t.Status != Domain.Enums.TaskManagementEnum.TaskStatus.Done)
            .CountAsync(cancellationToken);
    }

    public async Task<int> CountIncompleteTasksAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        return await _db.TaskItems
            .Where(t => t.ProjectId == projectId &&
                        !t.IsDeleted &&
                        !t.IsArchived &&
                        t.Status != Domain.Enums.TaskManagementEnum.TaskStatus.Done)
            .CountAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<TaskItem>> GetSubtasksAsync(
        Guid parentTaskId,
        CancellationToken cancellationToken = default)
    {
        return await _db.TaskItems
            .AsNoTracking()
            .Where(t => t.ParentTaskId == parentTaskId && !t.IsDeleted && !t.IsArchived)
            .ToListAsync(cancellationToken);
    }

    public Task<int> CountTasksInColumnExcludingAsync(
        Guid columnId,
        Guid? excludeTaskId,
        CancellationToken cancellationToken = default)
    {
        var query = _db.TaskItems.Where(x =>
            x.ColumnId == columnId &&
            !x.IsArchived &&
            !x.IsDeleted);

        if (excludeTaskId.HasValue && excludeTaskId.Value != Guid.Empty)
        {
            query = query.Where(x => x.Id != excludeTaskId.Value);
        }

        return query.CountAsync(cancellationToken);
    }

    public async Task<List<string>> GetTitlesByProjectIdAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        return await _db.TaskItems
            .AsNoTracking()
            .Where(t => t.ProjectId == projectId && !t.IsDeleted)
            .Select(t => t.Title)
            .ToListAsync(cancellationToken);
    }

    public async Task<(List<TaskItem> OverdueTasks, List<TaskItem> ReviewTasks)> GetRiskBottlenecksAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        var startOfTodayUtc = EnterpriseTaskManagement.Domain.Common.VietnamTime.GetTodayUtc();
        var overdueTasks = await _db.TaskItems
            .AsNoTracking()
            .Where(t => t.ProjectId == projectId && !t.IsDeleted && !t.IsArchived && t.DueDate.HasValue && t.DueDate.Value < startOfTodayUtc && t.Status != Domain.Enums.TaskManagementEnum.TaskStatus.Done)
            .OrderBy(t => t.DueDate)
            .Take(5)
            .ToListAsync(cancellationToken);

        var reviewTasks = await _db.TaskItems
            .AsNoTracking()
            .Where(t => t.ProjectId == projectId && !t.IsDeleted && t.Status == Domain.Enums.TaskManagementEnum.TaskStatus.Review)
            .OrderByDescending(t => t.UpdatedAt ?? t.CreatedAt)
            .Take(5)
            .ToListAsync(cancellationToken);

        return (overdueTasks, reviewTasks);
    }
}