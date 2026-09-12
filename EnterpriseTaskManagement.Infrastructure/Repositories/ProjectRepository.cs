using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Application.Features.Projects.Queries.ProjectList;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using DomainTaskStatus = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;

public sealed class ProjectRepository : IProjectRepository
{
    private readonly ApplicationDbContext _db;

    public ProjectRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    // ── Write ─────────────────────────────────────────────────────────────────

    public async Task AddAsync(Project project, CancellationToken cancellationToken = default)
    {
        await _db.Projects.AddAsync(project, cancellationToken);
    }

    // ── Existence checks ──────────────────────────────────────────────────────

    public Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        var normalized = code?.Trim().ToUpperInvariant() ?? string.Empty;
        return _db.Projects
            .AnyAsync(p => p.Code.ToUpper() == normalized, cancellationToken);
    }

    public Task<bool> ExistsAsync(Guid projectId, CancellationToken cancellationToken = default)
        => _db.Projects.AnyAsync(p => p.Id == projectId, cancellationToken);

    public Task<bool> BoardExistsAsync(Guid boardId, CancellationToken cancellationToken = default)
        => _db.KanbanBoards.AnyAsync(b => b.Id == boardId, cancellationToken);

    // ── Entity load ───────────────────────────────────────────────────────────

    public Task<Project?> GetByIdAsync(Guid projectId, CancellationToken cancellationToken = default)
        => _db.Projects.FirstOrDefaultAsync(p => p.Id == projectId, cancellationToken);

    // ── Read — projections ────────────────────────────────────────────────────

    public async Task<ProjectDetail?> GetDetailAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        var project = await _db.Projects
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == projectId, cancellationToken);
        
          var departmentName = await _db.Departments
            .AsNoTracking()
            .Where(d => d.Id == project.DepartmentId)
            .Select(d => d.Name)
            .FirstOrDefaultAsync(cancellationToken);

        var managerName = await _db.Users
            .AsNoTracking()
            .Where(u => u.Id == project.ManagerId)
            .Select(u => u.FullName)
            .FirstOrDefaultAsync(cancellationToken);
            if (project is null)
            return null;
        var members = await _db.ProjectMembers
            .AsNoTracking()
            .Where(m => m.ProjectId == projectId)
            .Select(m => new ProjectMemberSummary(
                m.EmployeeId,
                m.Role.ToString(),
                m.JoinedDate,
                m.IsActive))
            .ToListAsync(cancellationToken);

        var milestones = await _db.ProjectMilestones
            .AsNoTracking()
            .Where(m => m.ProjectId == projectId)
            .Select(m => new MilestoneSummary(
                m.Id,
                m.Title,
                m.StartDate,
                m.DueDate,
                m.Progress,
                m.Status.ToString()))
            .ToListAsync(cancellationToken);

        var boards = await _db.KanbanBoards
            .AsNoTracking()
            .Where(b => b.ProjectId == projectId)
            .Select(b => new BoardSummary(
                b.Id,
                b.Name,
                b.Description,
                b.BoardType.ToString(),
                b.IsDefault,
                b.IsActive,
                b.Columns.Count(c => c.IsActive),
                _db.TaskItems.Count(t => t.BoardId == b.Id && !t.IsArchived)))
            .ToListAsync(cancellationToken);

        return new ProjectDetail
        {
            Id = project.Id,
            Code = project.Code,
            Name = project.Name,
            Description = project.Description,
            DepartmentId = project.DepartmentId,
            ManagerId = project.ManagerId,
            ManagerName = managerName ?? string.Empty,
            DepartmentName = departmentName ?? string.Empty,
            StartDate = project.StartDate,
            EndDate = project.EndDate,
            Priority = project.Priority.ToString(),
            Status = project.Status.ToString(),
            IsActive = project.IsActive,
            CreatedAt = project.CreatedAt,
            UpdatedAt = project.UpdatedAt,
            Members = members,
            Milestones = milestones,
            Boards = boards
        };
    }

    public async Task<ProjectPage> GetPageAsync(
        ProjectListQuery query,
        CancellationToken cancellationToken = default)
    {
        var q = _db.Projects.AsNoTracking().AsQueryable();

        // ── Filters ──
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var s = query.Search.Trim().ToLower();
            q = q.Where(p =>
                p.Name.ToLower().Contains(s) ||
                p.Code.ToLower().Contains(s) ||
                p.Description.ToLower().Contains(s));
        }

        if (!string.IsNullOrWhiteSpace(query.Status) &&
            Enum.TryParse<ProjectStatus>(query.Status, true, out var status))
        {
            q = q.Where(p => p.Status == status);
        }

        if (query.DepartmentId.HasValue)
            q = q.Where(p => p.DepartmentId == query.DepartmentId.Value);

        if (query.ManagerId.HasValue)
            q = q.Where(p => p.ManagerId == query.ManagerId.Value);

        var totalCount = await q.CountAsync(cancellationToken);

        // ── Sort ──
        q = (query.SortBy?.ToLower(), query.SortDirection?.ToLower()) switch
        {
            ("name", "asc")       => q.OrderBy(p => p.Name),
            ("name", _)           => q.OrderByDescending(p => p.Name),
            ("code", "asc")       => q.OrderBy(p => p.Code),
            ("code", _)           => q.OrderByDescending(p => p.Code),
            ("startdate", "asc")  => q.OrderBy(p => p.StartDate),
            ("startdate", _)      => q.OrderByDescending(p => p.StartDate),
            ("status", "asc")     => q.OrderBy(p => p.Status),
            ("status", _)         => q.OrderByDescending(p => p.Status),
            (_, "asc")            => q.OrderBy(p => p.CreatedAt),
            _                     => q.OrderByDescending(p => p.CreatedAt)
        };

        var items = await q
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(p => new ProjectSummary(
                p.Id,
                p.Code,
                p.Name,
                p.Description,
                p.DepartmentId,
                p.ManagerId,
                p.StartDate,
                p.EndDate,
                p.Priority.ToString(),
                p.Status.ToString(),
                p.IsActive,
                p.CreatedAt,
                p.UpdatedAt))
            .ToListAsync(cancellationToken);

        return new ProjectPage
        {
            Items = items,
            TotalCount = totalCount,
            Page = query.Page,
            PageSize = query.PageSize
        };
    }

    public async Task<ProjectStatistics?> GetStatisticsAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        var project = await _db.Projects
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == projectId, cancellationToken);

        if (project is null)
            return null;

        var totalMembers = await _db.ProjectMembers
            .CountAsync(m => m.ProjectId == projectId, cancellationToken);

        var activeMembers = await _db.ProjectMembers
            .CountAsync(m => m.ProjectId == projectId && m.IsActive, cancellationToken);

        var totalMilestones = await _db.ProjectMilestones
            .CountAsync(m => m.ProjectId == projectId, cancellationToken);

        var completedMilestones = await _db.ProjectMilestones
            .CountAsync(
                m => m.ProjectId == projectId && m.Status == MilestoneStatus.Completed,
                cancellationToken);

        var totalBoards = await _db.KanbanBoards
            .CountAsync(b => b.ProjectId == projectId, cancellationToken);

        var boardIds = await _db.KanbanBoards
            .Where(b => b.ProjectId == projectId)
            .Select(b => b.Id)
            .ToListAsync(cancellationToken);

        var totalTasks = await _db.TaskItems
            .CountAsync(t => boardIds.Contains(t.BoardId) && !t.IsArchived, cancellationToken);

        var completedTasks = await _db.TaskItems
            .CountAsync(
                t => boardIds.Contains(t.BoardId) &&
                     !t.IsArchived &&
                     t.Status == DomainTaskStatus.Done,
                cancellationToken);

        return new ProjectStatistics
        {
            ProjectId = project.Id,
            ProjectName = project.Name,
            Status = project.Status.ToString(),
            TotalMembers = totalMembers,
            ActiveMembers = activeMembers,
            TotalMilestones = totalMilestones,
            CompletedMilestones = completedMilestones,
            TotalKanbanBoards = totalBoards,
            TotalTasks = totalTasks,
            CompletedTasks = completedTasks,
            CreatedDate = project.CreatedAt,
            StartDate = project.StartDate,
            EndDate = project.EndDate
        };
    }

    public async Task<ProjectProgress?> GetProgressAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        var project = await _db.Projects
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == projectId, cancellationToken);

        if (project is null)
            return null;

        var boardIds = await _db.KanbanBoards
            .Where(b => b.ProjectId == projectId)
            .Select(b => b.Id)
            .ToListAsync(cancellationToken);

        var tasks = await _db.TaskItems
            .AsNoTracking()
            .Where(t => boardIds.Contains(t.BoardId) && !t.IsArchived)
            .Select(t => new { t.Status, t.Progress })
            .ToListAsync(cancellationToken);

        var totalTasks = tasks.Count;
        var completedTasks = tasks.Count(t => t.Status == DomainTaskStatus.Done);
        var inProgressTasks = tasks.Count(t => t.Status == DomainTaskStatus.InProgress);
        var todoTasks = tasks.Count(t => t.Status == DomainTaskStatus.Todo);
        var overallProgress = totalTasks > 0
            ? (int)tasks.Average(t => t.Progress)
            : 0;

        var milestones = await _db.ProjectMilestones
            .AsNoTracking()
            .Where(m => m.ProjectId == projectId)
            .ToListAsync(cancellationToken);

        var milestoneBreakdown = milestones.Select(m => new MilestoneProgress(
            m.Id,
            m.Title,
            m.Progress,
            m.Status.ToString(),
            m.DueDate)).ToList();

        return new ProjectProgress
        {
            ProjectId = project.Id,
            ProjectName = project.Name,
            OverallProgress = overallProgress,
            TotalTasks = totalTasks,
            CompletedTasks = completedTasks,
            InProgressTasks = inProgressTasks,
            TodoTasks = todoTasks,
            TotalMilestones = milestones.Count,
            CompletedMilestones = milestones.Count(m => m.Status == MilestoneStatus.Completed),
            MilestoneBreakdown = milestoneBreakdown
        };
    }

    // ── Boards ────────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<BoardSummary>> GetBoardsAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        return await _db.KanbanBoards
            .AsNoTracking()
            .Where(b => b.ProjectId == projectId)
            .Select(b => new BoardSummary(
                b.Id,
                b.Name,
                b.Description,
                b.BoardType.ToString(),
                b.IsDefault,
                b.IsActive,
                b.Columns.Count(c => c.IsActive),
                _db.TaskItems.Count(t => t.BoardId == b.Id && !t.IsArchived)))
            .ToListAsync(cancellationToken);
    }

    public async Task<BoardDetail?> GetBoardDetailAsync(
        Guid projectId,
        Guid boardId,
        CancellationToken cancellationToken = default)
    {
        var board = await _db.KanbanBoards
            .AsNoTracking()
            .FirstOrDefaultAsync(
                b => b.Id == boardId && b.ProjectId == projectId,
                cancellationToken);

        if (board is null)
            return null;

        var columns = await _db.KanbanColumns
            .AsNoTracking()
            .Where(c => c.BoardId == boardId)
            .OrderBy(c => c.OrderIndex)
            .ToListAsync(cancellationToken);

        var taskItems = await _db.TaskItems
            .AsNoTracking()
            .Where(t => t.BoardId == boardId && !t.IsArchived)
            .OrderBy(t => t.ColumnId)
            .ThenBy(t => t.Position)
            .ToListAsync(cancellationToken);

        var columnDetails = columns.Select(col =>
        {
            var colTasks = taskItems
                .Where(t => t.ColumnId == col.Id)
                .Select(t => new TaskCard
                {
                    Id = t.Id,
                    ProjectId = t.ProjectId,
                    BoardId = t.BoardId,
                    ColumnId = t.ColumnId,
                    Title = t.Title,
                    Description = t.Description,
                    TaskType = t.TaskType.ToString(),
                    Priority = t.Priority.ToString(),
                    Status = t.Status.ToString(),
                    Position = t.Position,
                    Progress = t.Progress,
                    StoryPoint = t.StoryPoint,
                    EstimateHour = t.EstimateHour,
                    StartDate = t.StartDate,
                    DueDate = t.DueDate,
                    IsArchived = t.IsArchived,
                    CreatedAt = t.CreatedAt
                })
                .ToList();

            return new ColumnDetail
            {
                Id = col.Id,
                Name = col.Name,
                ColumnType = col.ColumnType.ToString(),
                OrderIndex = col.OrderIndex,
                WipLimit = col.WipLimit,
                Color = col.Color,
                IsCompletedColumn = col.IsCompletedColumn,
                IsActive = col.IsActive,
                Tasks = colTasks
            };
        }).ToList();

        return new BoardDetail
        {
            Id = board.Id,
            ProjectId = board.ProjectId,
            Name = board.Name,
            Description = board.Description,
            BoardType = board.BoardType.ToString(),
            IsDefault = board.IsDefault,
            IsActive = board.IsActive,
            Columns = columnDetails
        };
    }

    public async Task<IReadOnlyList<TaskCard>> GetBoardTasksAsync(
        Guid boardId,
        CancellationToken cancellationToken = default)
    {
        return await _db.TaskItems
            .AsNoTracking()
            .Where(t => t.BoardId == boardId && !t.IsArchived)
            .OrderBy(t => t.ColumnId)
            .ThenBy(t => t.Position)
            .Select(t => new TaskCard
            {
                Id = t.Id,
                ProjectId = t.ProjectId,
                BoardId = t.BoardId,
                ColumnId = t.ColumnId,
                Title = t.Title,
                Description = t.Description,
                TaskType = t.TaskType.ToString(),
                Priority = t.Priority.ToString(),
                Status = t.Status.ToString(),
                Position = t.Position,
                Progress = t.Progress,
                StoryPoint = t.StoryPoint,
                EstimateHour = t.EstimateHour,
                StartDate = t.StartDate,
                DueDate = t.DueDate,
                IsArchived = t.IsArchived,
                CreatedAt = t.CreatedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> MoveTaskAsync(
        Guid taskId,
        Guid columnId,
        int position,
        CancellationToken cancellationToken = default)
    {
        var task = await _db.TaskItems
            .FirstOrDefaultAsync(t => t.Id == taskId, cancellationToken);

        if (task is null)
            return false;

        var columnExists = await _db.KanbanColumns
            .AnyAsync(c => c.Id == columnId, cancellationToken);

        if (!columnExists)
            return false;

        var moveResult = task.MoveColumn(columnId);
        if (moveResult.IsFailure)
            return false;

        var posResult = task.SetPosition(position);
        if (posResult.IsFailure)
            return false;

        return true;
    }
}