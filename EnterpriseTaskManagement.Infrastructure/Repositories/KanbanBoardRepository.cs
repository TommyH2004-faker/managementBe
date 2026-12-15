using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Entities.Kanban;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;

public sealed class KanbanBoardRepository : IKanbanBoardRepository
{
    private readonly ApplicationDbContext _db;

    public KanbanBoardRepository(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(
        KanbanBoard board,
        CancellationToken cancellationToken = default)
    {
        await _db.KanbanBoards.AddAsync(
            board,
            cancellationToken);
    }

    public Task<KanbanBoard?> GetByIdAsync(
        Guid boardId,
        CancellationToken cancellationToken = default)
    {
        return _db.KanbanBoards
            .FirstOrDefaultAsync(
                x => x.Id == boardId,
                cancellationToken);
    }

    public Task<KanbanBoard?> GetByIdWithColumnsAsync(
        Guid boardId,
        CancellationToken cancellationToken = default)
    {
        return _db.KanbanBoards
            .Include(x => x.Columns)
            .FirstOrDefaultAsync(
                x => x.Id == boardId,
                cancellationToken);
    }

    public Task<bool> ExistsAsync(
        Guid boardId,
        CancellationToken cancellationToken = default)
    {
        return _db.KanbanBoards
            .AnyAsync(
                x => x.Id == boardId,
                cancellationToken);
    }

    public Task<bool> ExistsInProjectAsync(
        Guid boardId,
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        return _db.KanbanBoards
            .AnyAsync(
                x =>
                    x.Id == boardId &&
                    x.ProjectId == projectId,
                cancellationToken);
    }

    public async Task<IReadOnlyList<KanbanBoard>> GetByProjectIdAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        return await _db.KanbanBoards
            .AsNoTracking()
            .Where(x => x.ProjectId == projectId)
            .OrderByDescending(x => x.IsDefault)
            .ThenBy(x => x.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<BoardDetail?> GetBoardDetailAsync(
    Guid projectId,
    Guid boardId,
    CancellationToken cancellationToken = default)
{
    // 1. Lấy Board và Columns
    var board = await _db.KanbanBoards
        .AsNoTracking()
        .Include(b => b.Columns)
        .FirstOrDefaultAsync(
            b => b.Id == boardId &&
                 b.ProjectId == projectId,
            cancellationToken);

    if (board is null)
        return null;

    // 2. Lấy toàn bộ Task thuộc Board
    var tasks = await _db.TaskItems
        .AsNoTracking()
        .Where(t =>
            t.ProjectId == projectId &&
            t.BoardId == boardId &&
            !t.IsArchived &&
            !t.IsDeleted)
        .OrderBy(t => t.ColumnId)
        .ThenBy(t => t.Position)
        .Select(t => new TaskCard
        {
            // Identity
            Id = t.Id,
            ProjectId = t.ProjectId,
            BoardId = t.BoardId,
            ColumnId = t.ColumnId,

            // Basic information
            Title = t.Title,
            Description = t.Description,

            // Enums
            TaskType = t.TaskType.ToString(),
            Priority = t.Priority.ToString(),
            Status = t.Status.ToString(),

            // Progress
            Position = t.Position,
            Version = EF.Property<uint>(t, "xmin"),
            Progress = t.Progress,
            StoryPoint = t.StoryPoint,
            EstimateHour = t.EstimateHour,

            // Dates
            StartDate = t.StartDate,
            DueDate = t.DueDate,
            CreatedAt = t.CreatedAt,

            // Reporter
            ReporterId = t.ReporterId,

            ReporterName =
                _db.EmployeeProfiles
                    .Where(e => e.UserId == t.ReporterId)
                    .Select(e => e.FullName)
                    .FirstOrDefault()
                ?? _db.Users
                    .Where(u => u.Id == t.ReporterId)
                    .Select(u => u.FirstName + " " + u.LastName)
                    .FirstOrDefault()
                ?? string.Empty,

            // Archive
            IsArchived = t.IsArchived,

            // Assignees
            Assignees = _db.TaskAssignments
                .Where(a =>
                    a.TaskId == t.Id &&
                    a.IsActive)
                .Select(a => new TaskAssigneeCard
                {
                    Id = a.EmployeeId,

                    FullName =
                        _db.EmployeeProfiles
                            .Where(e => e.UserId == a.EmployeeId || e.Id == a.EmployeeId)
                            .Select(e => e.FullName)
                            .FirstOrDefault()
                        ?? _db.Users
                            .Where(u => u.Id == a.EmployeeId)
                            .Select(u => u.FirstName + " " + u.LastName)
                            .FirstOrDefault()
                        ?? string.Empty,

                    Username = _db.Users
                        .Where(u => u.Id == a.EmployeeId)
                        .Select(u => u.Username.Value)
                        .FirstOrDefault() ?? string.Empty,

                    IsFormerMember =
                        !_db.Projects.Any(p =>
                            p.Id == t.ProjectId &&
                            (p.ManagerId == a.EmployeeId ||
                             _db.EmployeeProfiles.Any(ep =>
                                 (ep.Id == p.ManagerId && ep.UserId == a.EmployeeId) ||
                                 (ep.UserId == p.ManagerId && ep.Id == a.EmployeeId)))) &&
                        !_db.ProjectMembers.Any(pm =>
                            pm.ProjectId == t.ProjectId &&
                            pm.IsActive &&
                            (pm.EmployeeId == a.EmployeeId ||
                             _db.EmployeeProfiles.Any(ep =>
                                 (ep.Id == pm.EmployeeId && ep.UserId == a.EmployeeId) ||
                                 (ep.UserId == pm.EmployeeId && ep.Id == a.EmployeeId))))
                })
                .ToList(),

            // Labels
            Labels = _db.TaskLabels
                .Where(l =>
                    l.TaskId == t.Id &&
                    l.IsActive)
                .Join(
                    _db.Labels.Where(lb => !lb.IsDeleted),
                    l => l.LabelId,
                    lb => lb.Id,
                    (l, lb) => new TaskLabelCard
                    {
                        Id = lb.Id,
                        Name = lb.Name,
                        Color = lb.Color
                    })
                .ToList()
        })
        .ToListAsync(cancellationToken);

    // 3. Mapping Board Detail
    return new BoardDetail
    {
        Id = board.Id,
        ProjectId = board.ProjectId,
        Name = board.Name,
        Description = board.Description,
        BoardType = board.BoardType.ToString(),
        IsDefault = board.IsDefault,

        // 4. Mapping Columns và Tasks
        Columns = board.Columns
            .OrderBy(c => c.OrderIndex)
            .Select(c => new ColumnDetail
            {
                Id = c.Id,
                Name = c.Name,
                ColumnType = c.ColumnType.ToString(),
                OrderIndex = c.OrderIndex,
                WipLimit = c.WipLimit,
                Color = c.Color,
                IsCompletedColumn = c.IsCompletedColumn,

                Tasks = tasks
                    .Where(t => t.ColumnId == c.Id)
                    .OrderBy(t => t.Position)
                    .ToList()
            })
            .ToList()
    };
}
    public async Task<bool> BoardExistsAsync(
    Guid projectId,
    Guid boardId,
    CancellationToken cancellationToken = default)
{
    return await _db.KanbanBoards
        .AsNoTracking()
        .AnyAsync(
            b =>
                b.Id == boardId &&
                b.ProjectId == projectId,
            cancellationToken);
}

    public async Task<IReadOnlyList<BoardSummary>> GetBoardsDetailAsync(Guid projectId, Guid boardId, CancellationToken cancellationToken = default)
    {
       var boards = await _db.KanbanBoards
            .AsNoTracking()
            .Where(b => b.ProjectId == projectId)
            .OrderByDescending(b => b.IsDefault)
            .ThenBy(b => b.Name)
            .Select(b => new BoardSummary(
                b.Id,
                b.Name,
                b.Description,
                b.BoardType.ToString(),
                b.IsDefault,
                b.Columns.Count,
                _db.TaskItems.Count(t => t.BoardId == b.Id && !t.IsArchived && !t.IsDeleted)))
            .ToListAsync(cancellationToken);

        return boards;
    }
    public async Task<IReadOnlyList<BoardSummary>> GetBoardsAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        var boards = await _db.KanbanBoards
            .AsNoTracking()
            .Where(b => b.ProjectId == projectId)
            .OrderByDescending(b => b.IsDefault)
            .ThenBy(b => b.Name)
            .Select(b => new BoardSummary(
                b.Id,
                b.Name,
                b.Description,
                b.BoardType.ToString(),
                b.IsDefault,
                b.Columns.Count,
                _db.TaskItems.Count(t => t.BoardId == b.Id && !t.IsArchived && !t.IsDeleted)))
            .ToListAsync(cancellationToken);

        return boards;
    }

    public async Task<bool> ExistsProjectBoardAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await _db.KanbanBoards
            .AsNoTracking()
            .AnyAsync(
                b => b.ProjectId == projectId,
                cancellationToken);
    }

    //     public async Task<IReadOnlyList<TaskCard>> GetBoardTasksAsync(
    //     Guid projectId,
    //     Guid boardId,
    //     CancellationToken cancellationToken = default)
    // {
    //     var tasks = await _db.TaskItems
    //         .AsNoTracking()
    //         .Where(t =>
    //             t.ProjectId == projectId &&
    //             t.BoardId == boardId &&
    //             !t.IsArchived &&
    //             !t.IsDeleted)
    //         .OrderBy(t => t.ColumnId)
    //         .ThenBy(t => t.Position)
    //         .Select(t => new TaskCard
    //         {
    //             Id = t.Id,
    //             ProjectId = t.ProjectId,
    //             BoardId = t.BoardId,
    //             ColumnId = t.ColumnId,

    //             Title = t.Title,
    //             Description = t.Description,

    //             TaskType = t.TaskType.ToString(),
    //             Priority = t.Priority.ToString(),
    //             Status = t.Status.ToString(),

    //             Position = t.Position,
    //             Progress = t.Progress,
    //             StoryPoint = t.StoryPoint,
    //             EstimateHour = t.EstimateHour,

    //             StartDate = t.StartDate,
    //             DueDate = t.DueDate,

    //             ReporterId = t.ReporterId,

    //             IsArchived = t.IsArchived,
    //             CreatedAt = t.CreatedAt,

    //             Assignees = t.Assignees
    //             .Where(a => a.IsActive)
    //             .Select(a => new TaskAssigneeCard
    //             {
    //                 Id = a.EmployeeId,

    //                 FullName = _db.EmployeeProfiles
    //                     .Where(e => e.UserId == a.EmployeeId)
    //                     .Select(e => e.FullName)
    //                     .FirstOrDefault() ?? string.Empty,

    //                 Username = _db.EmployeeProfiles
    //                     .Where(e => e.UserId == a.EmployeeId)
    //                     .Select(e => e.User.FullName)
    //                     .FirstOrDefault() ?? string.Empty
    //             })
    //             .ToList(),

    //             Labels = t.TaskLabels
    //                 .Where(l => l.IsActive)
    //                 .Select(l => new TaskLabelCard
    //                 {
    //                     Id = l.LabelId
    //                 })
    //                 .ToList()
    //         })
    //         .ToListAsync(cancellationToken);

    //     return tasks;
    // }
   public async Task<IReadOnlyList<TaskCard>> GetBoardTasksAsync(
    Guid projectId,
    Guid boardId,
    CancellationToken cancellationToken = default)
{
    var tasks = await _db.TaskItems
        .AsNoTracking()
        .Where(t =>
            t.ProjectId == projectId &&
            t.BoardId == boardId &&
            !t.IsArchived &&
            !t.IsDeleted)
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
            Version = EF.Property<uint>(t, "xmin"),
            Progress = t.Progress,
            StoryPoint = t.StoryPoint,
            EstimateHour = t.EstimateHour,

            StartDate = t.StartDate,
            DueDate = t.DueDate,

            // Reporter
            ReporterId = t.ReporterId,
            ReporterName =
                _db.EmployeeProfiles
                    .Where(e => e.UserId == t.ReporterId)
                    .Select(e => e.FullName)
                    .FirstOrDefault()
                ?? _db.Users
                    .Where(u => u.Id == t.ReporterId)
                    .Select(u => u.FirstName + " " + u.LastName)
                    .FirstOrDefault()
                ?? string.Empty,

            IsArchived = t.IsArchived,
            CreatedAt = t.CreatedAt,

            // Assignees
            Assignees = _db.TaskAssignments
                .Where(a =>
                    a.TaskId == t.Id &&
                    a.IsActive)
                .Select(a => new TaskAssigneeCard
                {
                    Id = a.EmployeeId,

                    FullName =
                        _db.EmployeeProfiles
                            .Where(e => e.UserId == a.EmployeeId || e.Id == a.EmployeeId)
                            .Select(e => e.FullName)
                            .FirstOrDefault()
                        ?? _db.Users
                            .Where(u => u.Id == a.EmployeeId)
                            .Select(u => u.FirstName + " " + u.LastName)
                            .FirstOrDefault()
                        ?? string.Empty,

                    Username = _db.Users
                        .Where(u => u.Id == a.EmployeeId)
                        .Select(u => u.Username.Value)
                        .FirstOrDefault() ?? string.Empty,

                    IsFormerMember =
                        !_db.Projects.Any(p =>
                            p.Id == t.ProjectId &&
                            (p.ManagerId == a.EmployeeId ||
                             _db.EmployeeProfiles.Any(ep =>
                                 (ep.Id == p.ManagerId && ep.UserId == a.EmployeeId) ||
                                 (ep.UserId == p.ManagerId && ep.Id == a.EmployeeId)))) &&
                        !_db.ProjectMembers.Any(pm =>
                            pm.ProjectId == t.ProjectId &&
                            pm.IsActive &&
                            (pm.EmployeeId == a.EmployeeId ||
                             _db.EmployeeProfiles.Any(ep =>
                                 (ep.Id == pm.EmployeeId && ep.UserId == a.EmployeeId) ||
                                 (ep.UserId == pm.EmployeeId && ep.Id == a.EmployeeId))))
                })
                .ToList(),

            // Labels
            Labels = _db.TaskLabels
                .Where(l =>
                    l.TaskId == t.Id &&
                    l.IsActive)
                .Join(
                    _db.Labels.Where(lb => !lb.IsDeleted),
                    l => l.LabelId,
                    lb => lb.Id,
                    (l, lb) => new TaskLabelCard
                    {
                        Id = lb.Id,
                        Name = lb.Name,
                        Color = lb.Color
                    })
                .ToList()
        })
        .ToListAsync(cancellationToken);

    return tasks;
}
    //     public async Task<IReadOnlyList<TaskCard>> GetProjectTasksAsync(
    //     Guid projectId,
    //     CancellationToken cancellationToken = default)
    // {
    //     var tasks = await _db.TaskItems
    //         .AsNoTracking()
    //         .Where(t =>
    //             t.ProjectId == projectId &&
    //             !t.IsArchived &&
    //             !t.IsDeleted)
    //         .OrderBy(t => t.BoardId)
    //         .ThenBy(t => t.ColumnId)
    //         .ThenBy(t => t.Position)
    //         .Select(t => new TaskCard
    //         {
    //             Id = t.Id,
    //             ProjectId = t.ProjectId,
    //             BoardId = t.BoardId,
    //             ColumnId = t.ColumnId,

    //             Title = t.Title,
    //             Description = t.Description,

    //             TaskType = t.TaskType.ToString(),
    //             Priority = t.Priority.ToString(),
    //             Status = t.Status.ToString(),

    //             Position = t.Position,
    //             Progress = t.Progress,
    //             StoryPoint = t.StoryPoint,
    //             EstimateHour = t.EstimateHour,

    //             StartDate = t.StartDate,
    //             DueDate = t.DueDate,

    //             IsArchived = t.IsArchived,
    //             CreatedAt = t.CreatedAt
    //         })
    //         .ToListAsync(cancellationToken);

    //     return tasks;
    // }

    public async Task<IReadOnlyList<TaskCard>> GetProjectTasksAsync(
    Guid projectId,
    CancellationToken cancellationToken = default)
{
    var tasks = await _db.TaskItems
        .AsNoTracking()
        .Where(t =>
            t.ProjectId == projectId &&
            !t.IsArchived &&
            !t.IsDeleted)
        .OrderBy(t => t.BoardId)
        .ThenBy(t => t.ColumnId)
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
            Version = EF.Property<uint>(t, "xmin"),
            Progress = t.Progress,
            StoryPoint = t.StoryPoint,
            EstimateHour = t.EstimateHour,

            StartDate = t.StartDate,
            DueDate = t.DueDate,

            // Reporter
            ReporterId = t.ReporterId,
            ReporterName =
                _db.EmployeeProfiles
                    .Where(e => e.UserId == t.ReporterId)
                    .Select(e => e.FullName)
                    .FirstOrDefault()
                ?? _db.Users
                    .Where(u => u.Id == t.ReporterId)
                    .Select(u => u.FirstName + " " + u.LastName)
                    .FirstOrDefault()
                ?? string.Empty,

            IsArchived = t.IsArchived,
            CreatedAt = t.CreatedAt,

            // Assignees
            Assignees = _db.TaskAssignments
                .Where(a => a.TaskId == t.Id && a.IsActive)
                .Select(a => new TaskAssigneeCard
                {
                    Id = a.EmployeeId,
                    FullName =
                        _db.EmployeeProfiles
                            .Where(e => e.UserId == a.EmployeeId || e.Id == a.EmployeeId)
                            .Select(e => e.FullName)
                            .FirstOrDefault()
                        ?? _db.Users
                            .Where(u => u.Id == a.EmployeeId)
                            .Select(u => u.FirstName + " " + u.LastName)
                            .FirstOrDefault()
                        ?? string.Empty,
                    Username = _db.Users
                        .Where(u => u.Id == a.EmployeeId)
                        .Select(u => u.Username.Value)
                        .FirstOrDefault() ?? string.Empty,
                    IsFormerMember =
                        !_db.Projects.Any(p =>
                            p.Id == t.ProjectId &&
                            (p.ManagerId == a.EmployeeId ||
                             _db.EmployeeProfiles.Any(ep =>
                                 (ep.Id == p.ManagerId && ep.UserId == a.EmployeeId) ||
                                 (ep.UserId == p.ManagerId && ep.Id == a.EmployeeId)))) &&
                        !_db.ProjectMembers.Any(pm =>
                            pm.ProjectId == t.ProjectId &&
                            pm.IsActive &&
                            (pm.EmployeeId == a.EmployeeId ||
                             _db.EmployeeProfiles.Any(ep =>
                                 (ep.Id == pm.EmployeeId && ep.UserId == a.EmployeeId) ||
                                 (ep.UserId == pm.EmployeeId && ep.Id == a.EmployeeId))))
                })
                .ToList(),

            // Labels
            Labels = _db.TaskLabels
                .Where(l => l.TaskId == t.Id && l.IsActive)
                .Join(
                    _db.Labels.Where(lb => !lb.IsDeleted),
                    l => l.LabelId,
                    lb => lb.Id,
                    (l, lb) => new TaskLabelCard
                    {
                        Id = lb.Id,
                        Name = lb.Name,
                        Color = lb.Color
                    })
                .ToList()
        })
        .ToListAsync(cancellationToken);

    return tasks;
}
}