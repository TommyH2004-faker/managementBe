// using EnterpriseTaskManagement.Application.Features.Projects;
// using EnterpriseTaskManagement.Application.Features.Projects.Queries.ProjectList;
// using EnterpriseTaskManagement.Application.Repositories;
// using EnterpriseTaskManagement.Domain.Entities.ProjectManagement;
// using EnterpriseTaskManagement.Domain.Enums.ProjectManagementEnum;
// using EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum;
// using EnterpriseTaskManagement.Infrastructure.Persistence;
// using Microsoft.EntityFrameworkCore;
// using DomainTaskStatus = EnterpriseTaskManagement.Domain.Enums.TaskManagementEnum.TaskStatus;

// namespace EnterpriseTaskManagement.Infrastructure.Repositories;

// public sealed class ProjectRepository : IProjectRepository
// {
//     private readonly ApplicationDbContext _db;

//     public ProjectRepository(ApplicationDbContext db)
//     {
//         _db = db;
//     }

//     // ── Write ─────────────────────────────────────────────────────────────────

//     public async Task AddAsync(Project project, CancellationToken cancellationToken = default)
//     {
//         await _db.Projects.AddAsync(project, cancellationToken);
//     }

//     // ── Existence checks ──────────────────────────────────────────────────────

//     public Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken = default)
//     {
//         var normalized = code?.Trim().ToUpperInvariant() ?? string.Empty;
//         return _db.Projects
//             .AnyAsync(p => p.Code.ToUpper() == normalized, cancellationToken);
//     }

//     public Task<bool> ExistsAsync(Guid projectId, CancellationToken cancellationToken = default)
//         => _db.Projects.AnyAsync(p => p.Id == projectId, cancellationToken);

    

//     // ── Entity load ───────────────────────────────────────────────────────────

//    public  async Task<Project?> GetByIdAsync(
//     Guid projectId,
//     CancellationToken cancellationToken = default)
// {
//     if (projectId == Guid.Empty)
//         return null;

//     return await _db.Projects
//         .FirstOrDefaultAsync(
//             p => p.Id == projectId,
//             cancellationToken);
// }

//     // ── Read — projections ────────────────────────────────────────────────────

//     public async Task<ProjectDetail?> GetDetailAsync(
//         Guid projectId,
//         CancellationToken cancellationToken = default)
//     {
//         var project = await _db.Projects
//             .AsNoTracking()
//             .FirstOrDefaultAsync(p => p.Id == projectId, cancellationToken);
        
//           var departmentName = await _db.Departments
//             .AsNoTracking()
//             .Where(d => d.Id == project.DepartmentId)
//             .Select(d => d.Name)
//             .FirstOrDefaultAsync(cancellationToken);

//         var managerName = await _db.Users
//             .AsNoTracking()
//             .Where(u => u.Id == project.ManagerId)
//             .Select(u => u.FullName)
//             .FirstOrDefaultAsync(cancellationToken);
//             if (project is null)
//             return null;
//         var members = await _db.ProjectMembers
//             .AsNoTracking()
//             .Where(m => m.ProjectId == projectId)
//             .Select(m => new ProjectMemberSummary(
//                 m.EmployeeId,
//                 m.Role.ToString(),
//                 m.JoinedDate,
//                 m.IsActive))
//             .ToListAsync(cancellationToken);

//         var milestones = await _db.ProjectMilestones
//             .AsNoTracking()
//             .Where(m => m.ProjectId == projectId)
//             .Select(m => new MilestoneSummary(
//                 m.Id,
//                 m.Title,
//                 m.StartDate,
//                 m.DueDate,
//                 m.Progress,
//                 m.Status.ToString()))
//             .ToListAsync(cancellationToken);

//         var boards = await _db.KanbanBoards
//             .AsNoTracking()
//             .Where(b => b.ProjectId == projectId)
//             .Select(b => new BoardSummary(
//                 b.Id,
//                 b.Name,
//                 b.Description,
//                 b.BoardType.ToString(),
//                 b.IsDefault,
//                 b.Columns.Count(c => !c.IsDeleted),
//                 _db.TaskItems.Count(t => t.BoardId == b.Id && !t.IsArchived)))
//             .ToListAsync(cancellationToken);

//         return new ProjectDetail
//         {
//             Id = project.Id,
//             Code = project.Code,
//             Name = project.Name,
//             Description = project.Description,
//             DepartmentId = project.DepartmentId,
//             ManagerId = project.ManagerId,
//             ManagerName = managerName ?? string.Empty,
//             DepartmentName = departmentName ?? string.Empty,
//             StartDate = project.StartDate,
//             EndDate = project.EndDate,
//             Priority = project.Priority.ToString(),
//             Status = project.Status.ToString(),
//             IsActive = project.IsActive,
//             CreatedAt = project.CreatedAt,
//             UpdatedAt = project.UpdatedAt,
//             Members = members,
//             Milestones = milestones,
//             Boards = boards
//         };
//     }

//     public async Task<ProjectPage> GetPageAsync(
//         ProjectListQuery query,
//         CancellationToken cancellationToken = default)
//     {
//         var q = _db.Projects.AsNoTracking().AsQueryable();

//         // ── Filters ──
//         if (!string.IsNullOrWhiteSpace(query.Search))
//         {
//             var s = query.Search.Trim().ToLower();
//             q = q.Where(p =>
//                 p.Name.ToLower().Contains(s) ||
//                 p.Code.ToLower().Contains(s) ||
//                 p.Description.ToLower().Contains(s));
//         }

//         if (!string.IsNullOrWhiteSpace(query.Status) &&
//             Enum.TryParse<ProjectStatus>(query.Status, true, out var status))
//         {
//             q = q.Where(p => p.Status == status);
//         }

//         if (query.DepartmentId.HasValue)
//             q = q.Where(p => p.DepartmentId == query.DepartmentId.Value);

//         if (query.ManagerId.HasValue)
//             q = q.Where(p => p.ManagerId == query.ManagerId.Value);

//         var totalCount = await q.CountAsync(cancellationToken);

//         // ── Sort ──
//         q = (query.SortBy?.ToLower(), query.SortDirection?.ToLower()) switch
//         {
//             ("name", "asc")       => q.OrderBy(p => p.Name),
//             ("name", _)           => q.OrderByDescending(p => p.Name),
//             ("code", "asc")       => q.OrderBy(p => p.Code),
//             ("code", _)           => q.OrderByDescending(p => p.Code),
//             ("startdate", "asc")  => q.OrderBy(p => p.StartDate),
//             ("startdate", _)      => q.OrderByDescending(p => p.StartDate),
//             ("status", "asc")     => q.OrderBy(p => p.Status),
//             ("status", _)         => q.OrderByDescending(p => p.Status),
//             (_, "asc")            => q.OrderBy(p => p.CreatedAt),
//             _                     => q.OrderByDescending(p => p.CreatedAt)
//         };

//         var items = await q
//             .Skip((query.Page - 1) * query.PageSize)
//             .Take(query.PageSize)
//             .Select(p => new ProjectSummary(
//                 p.Id,
//                 p.Code,
//                 p.Name,
//                 p.Description,
//                 p.DepartmentId,
//                 p.ManagerId,
//                 _db.Departments
//                     .Where(d => d.Id == p.DepartmentId)
//                     .Select(d => d.Name)
//                     .FirstOrDefault() ?? string.Empty,
//                 _db.Users
//                     .Where(u => u.Id == p.ManagerId)
//                     .Select(u => u.FullName)
//                     .FirstOrDefault() ?? string.Empty,
//                 p.StartDate,
//                 p.EndDate,
//                 p.Priority.ToString(),
//                 p.Status.ToString(),
//                 p.IsActive,
//                 p.CreatedAt,
//                 p.UpdatedAt,
                
//                 // Đếm số thành viên ĐANG HOẠT ĐỘNG trong dự án (thêm && pm.IsActive)
//                 _db.ProjectMembers.Count(pm => pm.ProjectId == p.Id && pm.IsActive),
                
//                 // Đếm tổng số task (nếu Task cũng có IsDeleted thì thêm vào đây)
//                 _db.TaskItems.Count(t => t.ProjectId == p.Id && !t.IsDeleted),
                
//                 // Tính phần trăm tiến độ
//                 _db.TaskItems.Any(t => t.ProjectId == p.Id) 
//                     ? (int)Math.Round((double)_db.TaskItems.Count(t => t.ProjectId == p.Id && t.Status == DomainTaskStatus.Done) / _db.TaskItems.Count(t => t.ProjectId == p.Id) * 100) 
//                     : 0
//             ))
//             .ToListAsync(cancellationToken);

//         return new ProjectPage
//         {
//             Items = items,
//             TotalCount = totalCount,
//             Page = query.Page,
//             PageSize = query.PageSize
//         };
//     }

//     public async Task<ProjectStatistics?> GetStatisticsAsync(
//         Guid projectId,
//         CancellationToken cancellationToken = default)
//     {
//         var project = await _db.Projects
//             .AsNoTracking()
//             .FirstOrDefaultAsync(p => p.Id == projectId, cancellationToken);

//         if (project is null)
//             return null;

//         var totalMembers = await _db.ProjectMembers
//             .CountAsync(m => m.ProjectId == projectId, cancellationToken);

//         var activeMembers = await _db.ProjectMembers
//             .CountAsync(m => m.ProjectId == projectId && m.IsActive, cancellationToken);

//         var totalMilestones = await _db.ProjectMilestones
//             .CountAsync(m => m.ProjectId == projectId, cancellationToken);

//         var completedMilestones = await _db.ProjectMilestones
//             .CountAsync(
//                 m => m.ProjectId == projectId && m.Status == MilestoneStatus.Completed,
//                 cancellationToken);

//         var totalBoards = await _db.KanbanBoards
//             .CountAsync(b => b.ProjectId == projectId, cancellationToken);

//         var boardIds = await _db.KanbanBoards
//             .Where(b => b.ProjectId == projectId)
//             .Select(b => b.Id)
//             .ToListAsync(cancellationToken);

//         var totalTasks = await _db.TaskItems
//             .CountAsync(t => boardIds.Contains(t.BoardId) && !t.IsArchived , cancellationToken);

//         var completedTasks = await _db.TaskItems
//             .CountAsync(
//                 t => boardIds.Contains(t.BoardId) &&
//                      !t.IsArchived &&
//                      t.Status == DomainTaskStatus.Done,
//                 cancellationToken);

//         return new ProjectStatistics
//         {
//             ProjectId = project.Id,
//             ProjectName = project.Name,
//             Status = project.Status.ToString(),
//             TotalMembers = totalMembers,
//             ActiveMembers = activeMembers,
//             TotalMilestones = totalMilestones,
//             CompletedMilestones = completedMilestones,
//             TotalKanbanBoards = totalBoards,
//             TotalTasks = totalTasks,
//             CompletedTasks = completedTasks,
//             CreatedDate = project.CreatedAt,
//             StartDate = project.StartDate,
//             EndDate = project.EndDate
//         };
//     }

//     // public async Task<ProjectProgress?> GetProgressAsync(
//     //     Guid projectId,
//     //     CancellationToken cancellationToken = default)
//     // {
//     //     var project = await _db.Projects
//     //         .AsNoTracking()
//     //         .FirstOrDefaultAsync(p => p.Id == projectId, cancellationToken);

//     //     if (project is null)
//     //         return null;

//     //     var boardIds = await _db.KanbanBoards
//     //         .Where(b => b.ProjectId == projectId)
//     //         .Select(b => b.Id)
//     //         .ToListAsync(cancellationToken);

//     //     var tasks = await _db.TaskItems
//     //         .AsNoTracking()
//     //         .Where(t => boardIds.Contains(t.BoardId) && !t.IsArchived)
//     //         .Select(t => new { t.Status, t.Progress })
//     //         .ToListAsync(cancellationToken);

//     //     var totalTasks = tasks.Count;
//     //     var completedTasks = tasks.Count(t => t.Status == DomainTaskStatus.Done);
//     //     var inProgressTasks = tasks.Count(t => t.Status == DomainTaskStatus.InProgress);
//     //     var todoTasks = tasks.Count(t => t.Status == DomainTaskStatus.Todo);
//     //     var overallProgress = totalTasks > 0
//     //         ? (int)tasks.Average(t => t.Progress)
//     //         : 0;

//     //     var milestones = await _db.ProjectMilestones
//     //         .AsNoTracking()
//     //         .Where(m => m.ProjectId == projectId)
//     //         .ToListAsync(cancellationToken);

//     //     var milestoneBreakdown = milestones.Select(m => new MilestoneProgress(
//     //         m.Id,
//     //         m.Title,
//     //         m.Progress,
//     //         m.Status.ToString(),
//     //         m.DueDate)).ToList();

//     //     return new ProjectProgress
//     //     {
//     //         ProjectId = project.Id,
//     //         ProjectName = project.Name,
//     //         OverallProgress = overallProgress,
//     //         TotalTasks = totalTasks,
//     //         CompletedTasks = completedTasks,
//     //         InProgressTasks = inProgressTasks,
//     //         TodoTasks = todoTasks,
//     //         TotalMilestones = milestones.Count,
//     //         CompletedMilestones = milestones.Count(m => m.Status == MilestoneStatus.Completed),
//     //         MilestoneBreakdown = milestoneBreakdown
//     //     };
//     // }
//     public async Task<ProjectProgress?> GetProgressAsync(
//     Guid projectId,
//     CancellationToken cancellationToken = default)
// {
//     var project = await _db.Projects
//         .AsNoTracking()
//         .FirstOrDefaultAsync(
//             p => p.Id == projectId,
//             cancellationToken);

//     if (project is null)
//         return null;

//     var boardIds = await _db.KanbanBoards
//         .Where(b => b.ProjectId == projectId)
//         .Select(b => b.Id)
//         .ToListAsync(cancellationToken);

//     // Chỉ tính các Task chưa bị archive và chưa bị soft delete
//     var tasks = await _db.TaskItems
//         .AsNoTracking()
//         .Where(t =>
//             boardIds.Contains(t.BoardId) &&
//             !t.IsArchived &&
//             !t.IsDeleted)
//         .Select(t => new
//         {
//             t.Status,
//             t.Progress
//         })
//         .ToListAsync(cancellationToken);

//     var totalTasks = tasks.Count;

//     var completedTasks = tasks.Count(
//         t => t.Status == DomainTaskStatus.Done);

//     var inProgressTasks = tasks.Count(
//         t => t.Status == DomainTaskStatus.InProgress);

//     var todoTasks = tasks.Count(
//         t => t.Status == DomainTaskStatus.Todo);

//     var overallProgress = totalTasks > 0
//         ? (int)tasks.Average(t => t.Progress)
//         : 0;

//     var milestones = await _db.ProjectMilestones
//         .AsNoTracking()
//         .Where(m => m.ProjectId == projectId)
//         .ToListAsync(cancellationToken);

//     var milestoneBreakdown = milestones
//         .Select(m => new MilestoneProgress(
//             m.Id,
//             m.Title,
//             m.Progress,
//             m.Status.ToString(),
//             m.DueDate))
//         .ToList();

//     return new ProjectProgress
//     {
//         ProjectId = project.Id,
//         ProjectName = project.Name,
//         OverallProgress = overallProgress,

//         TotalTasks = totalTasks,
//         CompletedTasks = completedTasks,
//         InProgressTasks = inProgressTasks,
//         TodoTasks = todoTasks,

//         TotalMilestones = milestones.Count,
//         CompletedMilestones = milestones.Count(
//             m => m.Status == MilestoneStatus.Completed),

//         MilestoneBreakdown = milestoneBreakdown
//     };
// }
//         public async Task<List<ProjectMember>> GetMembersByProjectIdAsync(
//         Guid projectId,
//         CancellationToken cancellationToken = default)
//     {
//         return await _db.ProjectMembers
//             .Where(x =>
//                 x.ProjectId == projectId &&
//                 x.IsActive)
//             .Include(x => x.User)
//                 .ThenInclude(x => x.EmployeeProfile)
//                     .ThenInclude(x => x.Department)
//             .Include(x => x.User)
//                 .ThenInclude(x => x.UserRoles)
//                     .ThenInclude(x => x.Role)
//             .ToListAsync(cancellationToken);
//     }
//         public async Task<ProjectMember?> GetMemberAsync(
//         Guid projectId,
//         Guid userId,
//         CancellationToken cancellationToken = default)
//     {
//         return await _db.ProjectMembers
//             .FirstOrDefaultAsync(
//                 x =>
//                     x.ProjectId == projectId &&
//                     x.EmployeeId == userId,
//                 cancellationToken);
//     }
//         public async Task AddMemberAsync(
//         ProjectMember member,
//         CancellationToken cancellationToken)
//     {
//         await _db.ProjectMembers.AddAsync(
//             member,
//             cancellationToken);
//     }
//         public async Task<int> CountAsync(
//         CancellationToken cancellationToken)
//     {
//         return await _db.Projects
//             .CountAsync(cancellationToken);
//     }
// }
using EnterpriseTaskManagement.Application.Features.Projects;
using EnterpriseTaskManagement.Application.Features.Projects.Queries.ProjectList;
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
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
    private readonly IProjectAccessService _access;
    private readonly ICurrentUser _currentUser;

    public ProjectRepository(
        ApplicationDbContext db,
        IProjectAccessService access,
        ICurrentUser currentUser)
    {
        _db = db;
        _access = access;
        _currentUser = currentUser;
    }

    // =========================================================
    // WRITE
    // =========================================================

    public async Task AddAsync(
        Project project,
        CancellationToken cancellationToken = default)
    {
        await _db.Projects.AddAsync(project, cancellationToken);
    }

    // =========================================================
    // EXISTENCE CHECKS
    // =========================================================

    public Task<bool> ExistsByCodeAsync(
        string code,
        CancellationToken cancellationToken = default)
    {
        var normalized = code?.Trim().ToUpperInvariant() ?? string.Empty;

        return _access.ApplyScope(_db.Projects).AnyAsync(
            p => p.Code.ToUpper() == normalized,
            cancellationToken);
    }

    public Task<bool> ExistsAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        return _access.ApplyScope(_db.Projects).AnyAsync(
            p => p.Id == projectId,
            cancellationToken);
    }

    // =========================================================
    // ENTITY LOAD
    // =========================================================

    public async Task<Project?> GetByIdAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        if (projectId == Guid.Empty)
            return null;

        return await _access.ApplyScope(_db.Projects).FirstOrDefaultAsync(
            p => p.Id == projectId,
            cancellationToken);
    }

    // =========================================================
    // PROJECT DETAIL
    // =========================================================

    public async Task<ProjectDetail?> GetDetailAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        var project = await _access.ApplyScope(_db.Projects)
            .AsNoTracking()
            .FirstOrDefaultAsync(
                p => p.Id == projectId,
                cancellationToken);

        if (project is null)
            return null;

        var departmentName = await _db.Departments
            .AsNoTracking()
            .Where(d => d.Id == project.DepartmentId)
            .Select(d => d.Name)
            .FirstOrDefaultAsync(cancellationToken);

        var managerName = await _db.Users
            .AsNoTracking()
            .Where(u => u.Id == project.ManagerId)
            .Select(u => u.FullName)
            .FirstOrDefaultAsync(cancellationToken)
            ?? await _db.EmployeeProfiles
                .AsNoTracking()
                .Where(e => e.Id == project.ManagerId)
                .Select(e => e.FullName)
                .FirstOrDefaultAsync(cancellationToken);

        var members = await _db.ProjectMembers
            .AsNoTracking()
            .Where(m => m.ProjectId == projectId && m.IsActive)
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
                b.Columns.Count,
                _db.TaskItems.Count(t =>
                    t.BoardId == b.Id &&
                    !t.IsArchived &&
                    !t.IsDeleted)))
            .ToListAsync(cancellationToken);

        var isCurrentUserProjectManager = _currentUser.UserId.HasValue &&
            await _access.IsProjectManagerAsync(project.Id, _currentUser.UserId.Value, cancellationToken);

        var isCurrentUserDepartmentHead = _currentUser.UserId.HasValue &&
            await _access.IsDepartmentHeadAsync(_currentUser.UserId.Value, project.DepartmentId, cancellationToken);

        var isCurrentUserDepartmentDeputy = !_currentUser.IsAdmin &&
            !isCurrentUserDepartmentHead &&
            isCurrentUserProjectManager &&
            _currentUser.UserId.HasValue &&
            await _access.IsDepartmentDeputyHeadForProjectAsync(project.Id, _currentUser.UserId.Value, cancellationToken);

        var hasInvalidManager = !await _access.IsProjectManagerValidAsync(project.Id, cancellationToken);

        var planningCycleKey = $"project-activate-req:{project.Id}:{(project.StatusChangedAt ?? project.CreatedAt).Ticks}";
        var legacyKey = $"project-activate-req:{project.Id}";
        var hasActivationRequest = project.Status == ProjectStatus.Planning &&
            await _db.Notifications
                .AsNoTracking()
                .AnyAsync(n => n.DeduplicationKey == planningCycleKey ||
                               (project.StatusChangedAt == null && n.DeduplicationKey == legacyKey),
                          cancellationToken);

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
            StatusReason = project.StatusReason,
            StatusChangedBy = project.StatusChangedBy,
            StatusChangedAt = project.StatusChangedAt,
            IsOverdue = Domain.Common.VietnamTime.IsProjectOverdue(project.EndDate, project.Status),
            OverdueDays = Domain.Common.VietnamTime.GetProjectOverdueDays(project.EndDate, project.Status),
            HasActivationRequest = hasActivationRequest,
            HasInvalidManager = hasInvalidManager,
            AllowedActions = ProjectPolicy.GetAllowedActions(
                project.Status,
                _currentUser.IsAdmin,
                isCurrentUserProjectManager,
                isCurrentUserDepartmentHead,
                isCurrentUserDepartmentDeputy),
            CreatedAt = project.CreatedAt,
            UpdatedAt = project.UpdatedAt,
            Members = members,
            Milestones = milestones,
            Boards = boards
        };
    }

    // =========================================================
    // PROJECT PAGINATION
    // =========================================================

    public async Task<ProjectPage> GetPageAsync(
        ProjectListQuery query,
        CancellationToken cancellationToken = default)
    {
        var q = _access.ApplyScope(_db.Projects)
            .AsNoTracking()
            .AsQueryable();

        // Filters
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var search = query.Search.Trim().ToLower();

            q = q.Where(p =>
                p.Name.ToLower().Contains(search) ||
                p.Code.ToLower().Contains(search) ||
                p.Description.ToLower().Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(query.Status) &&
            Enum.TryParse<ProjectStatus>(
                query.Status,
                true,
                out var status))
        {
            q = q.Where(p => p.Status == status);
        }

        if (query.DepartmentId.HasValue)
        {
            q = q.Where(
                p => p.DepartmentId == query.DepartmentId.Value);
        }

        if (query.ManagerId.HasValue)
        {
            q = q.Where(
                p => p.ManagerId == query.ManagerId.Value);
        }

        var totalCount = await q.CountAsync(cancellationToken);

        // Sort
        q = (query.SortBy?.ToLower(), query.SortDirection?.ToLower()) switch
        {
            ("name", "asc") => q.OrderBy(p => p.Name),
            ("name", _) => q.OrderByDescending(p => p.Name),

            ("code", "asc") => q.OrderBy(p => p.Code),
            ("code", _) => q.OrderByDescending(p => p.Code),

            ("startdate", "asc") => q.OrderBy(p => p.StartDate),
            ("startdate", _) => q.OrderByDescending(p => p.StartDate),

            ("status", "asc") => q.OrderBy(p => p.Status),
            ("status", _) => q.OrderByDescending(p => p.Status),

            (_, "asc") => q.OrderBy(p => p.CreatedAt),
            _ => q.OrderByDescending(p => p.CreatedAt)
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

                _db.Departments
                    .Where(d => d.Id == p.DepartmentId)
                    .Select(d => d.Name)
                    .FirstOrDefault() ?? string.Empty,

                _db.Users
                    .Where(u => u.Id == p.ManagerId)
                    .Select(u => u.FullName)
                    .FirstOrDefault() ?? string.Empty,

                p.StartDate,
                p.EndDate,
                p.Priority.ToString(),
                p.Status.ToString(),
                p.CreatedAt,
                p.UpdatedAt,

                // Số thành viên đang hoạt động.
                _db.ProjectMembers.Count(pm =>
                    pm.ProjectId == p.Id &&
                    pm.IsActive),

                // Chỉ đếm Leaf Task để không đếm Parent và Child hai lần.
                _db.TaskItems.Count(t =>
                    t.ProjectId == p.Id &&
                    !t.IsDeleted &&
                    !t.IsArchived &&
                    !_db.TaskItems.Any(child =>
                        child.ParentTaskId == t.Id &&
                        !child.IsDeleted &&
                        !child.IsArchived)),

                // Progress dự án:
                // Nếu có Leaf Task có StoryPoint > 0,
                // sử dụng trung bình có trọng số StoryPoint.
                _db.TaskItems.Any(t =>
                    t.ProjectId == p.Id &&
                    !t.IsDeleted &&
                    !t.IsArchived &&
                    t.StoryPoint > 0 &&
                    !_db.TaskItems.Any(child =>
                        child.ParentTaskId == t.Id &&
                        !child.IsDeleted &&
                        !child.IsArchived))
                    ? (int)Math.Round(
                        (double)_db.TaskItems
                            .Where(t =>
                                t.ProjectId == p.Id &&
                                !t.IsDeleted &&
                                !t.IsArchived &&
                                t.StoryPoint > 0 &&
                                !_db.TaskItems.Any(child =>
                                    child.ParentTaskId == t.Id &&
                                    !child.IsDeleted &&
                                    !child.IsArchived))
                            .Sum(t => t.Progress * t.StoryPoint)
                        /
                        _db.TaskItems
                            .Where(t =>
                                t.ProjectId == p.Id &&
                                !t.IsDeleted &&
                                !t.IsArchived &&
                                t.StoryPoint > 0 &&
                                !_db.TaskItems.Any(child =>
                                    child.ParentTaskId == t.Id &&
                                    !child.IsDeleted &&
                                    !child.IsArchived))
                            .Sum(t => t.StoryPoint))
                    : (_db.TaskItems.Any(t =>
                        t.ProjectId == p.Id &&
                        !t.IsDeleted &&
                        !t.IsArchived &&
                        !_db.TaskItems.Any(child =>
                            child.ParentTaskId == t.Id &&
                            !child.IsDeleted &&
                            !child.IsArchived))
                        ? (int)Math.Round(
                            (double)_db.TaskItems
                                .Where(t =>
                                    t.ProjectId == p.Id &&
                                    !t.IsDeleted &&
                                    !t.IsArchived &&
                                    !_db.TaskItems.Any(child =>
                                        child.ParentTaskId == t.Id &&
                                        !child.IsDeleted &&
                                        !child.IsArchived))
                                .Average(t => t.Progress))
                        : 0),
                false,
                0,
                null
            ))
            .ToListAsync(cancellationToken);

        var pageProjectIds = items.Select(x => x.Id).ToList();
        // 1A: Nếu dự án còn BẤT KỲ công việc nào chưa Done (kể cả công việc cha), tiến độ dự án tối đa 99%
        var projectsWithIncompleteTasks = pageProjectIds.Count > 0
            ? (await _db.TaskItems
                .AsNoTracking()
                .Where(t =>
                    pageProjectIds.Contains(t.ProjectId) &&
                    !t.IsDeleted &&
                    !t.IsArchived &&
                    t.Status != DomainTaskStatus.Done)
                .Select(t => t.ProjectId)
                .Distinct()
                .ToListAsync(cancellationToken))
                .ToHashSet()
            : new HashSet<Guid>();

        var candidateManagerIds = new HashSet<Guid>();
        var managedDepartmentIds = new HashSet<Guid>();
        var pmManagedProjectIds = new HashSet<Guid>();
        if (_currentUser.UserId is Guid curUid && curUid != Guid.Empty)
        {
            candidateManagerIds.Add(curUid);
            if (_currentUser.EmployeeId is Guid curEid && curEid != Guid.Empty)
                candidateManagerIds.Add(curEid);

            var empInfo = await _db.EmployeeProfiles
                .AsNoTracking()
                .Where(e => e.IsActive && e.UserId == curUid)
                .Select(e => new { e.Id, e.DepartmentId, e.PositionId })
                .FirstOrDefaultAsync(cancellationToken);

            if (empInfo is not null)
                candidateManagerIds.Add(empInfo.Id);

            var pmRoleProjectIds = await _db.ProjectMembers
                .AsNoTracking()
                .Where(pm =>
                    pm.IsActive &&
                    pm.Role == ProjectMemberRole.ProjectManager &&
                    candidateManagerIds.Contains(pm.EmployeeId))
                .Select(pm => pm.ProjectId)
                .ToListAsync(cancellationToken);
            foreach (var pid in pmRoleProjectIds)
                pmManagedProjectIds.Add(pid);

            var deptIdsByMgr = await _db.Departments
                .AsNoTracking()
                .Where(d => d.IsActive && d.ManagerUserId.HasValue && candidateManagerIds.Contains(d.ManagerUserId.Value))
                .Select(d => d.Id)
                .ToListAsync(cancellationToken);
            foreach (var did in deptIdsByMgr)
                managedDepartmentIds.Add(did);

            var deptIdsByHead = await _db.DepartmentMembers
                .AsNoTracking()
                .Where(dm => dm.IsActive && dm.Role == Domain.Enums.OrganizationEnum.DepartmentMemberRole.Head && dm.UserId == curUid)
                .Select(dm => dm.DepartmentId)
                .ToListAsync(cancellationToken);
            foreach (var did in deptIdsByHead)
                managedDepartmentIds.Add(did);

            if (empInfo is not null && empInfo.DepartmentId != Guid.Empty && empInfo.PositionId != Guid.Empty)
            {
                var pos = await _db.Positions
                    .AsNoTracking()
                    .Where(p => p.Id == empInfo.PositionId && p.IsActive)
                    .Select(p => new { p.Code, p.Name })
                    .FirstOrDefaultAsync(cancellationToken);

                if (pos is not null &&
                    Application.Handle.Department.DepartmentManagerSyncHelper.IsManagerPosition(pos.Code, pos.Name))
                {
                    var deptHasOtherManager = await _db.Departments
                        .AsNoTracking()
                        .AnyAsync(d => d.Id == empInfo.DepartmentId && d.IsActive && d.ManagerUserId.HasValue && !candidateManagerIds.Contains(d.ManagerUserId.Value), cancellationToken);
                    if (!deptHasOtherManager)
                        managedDepartmentIds.Add(empInfo.DepartmentId);
                }
            }
        }

        var nowUtc = DateTime.UtcNow;
        var enrichedItems = new List<ProjectSummary>(items.Count);
        foreach (var item in items)
        {
            var parsedStatus = Enum.Parse<ProjectStatus>(item.Status);
            var isOverdue = Domain.Common.VietnamTime.IsProjectOverdue(item.EndDate, parsedStatus, nowUtc);
            var overdueDays = Domain.Common.VietnamTime.GetProjectOverdueDays(item.EndDate, parsedStatus, nowUtc);

            var isItemManager = false;
            var isItemDepartmentDeputy = false;
            if (!_currentUser.IsAdmin && _currentUser.UserId is Guid pagedUserId && pagedUserId != Guid.Empty)
            {
                var mightBeManager =
                    pmManagedProjectIds.Contains(item.Id) ||
                    (item.ManagerId.HasValue && candidateManagerIds.Contains(item.ManagerId.Value)) ||
                    (item.DepartmentId.HasValue &&
                     item.DepartmentId.Value != Guid.Empty &&
                     managedDepartmentIds.Contains(item.DepartmentId.Value));

                if (mightBeManager)
                {
                    // R2 + R5: Gọi đúng nguồn chân lý ProjectAccessService.IsProjectManagerAsync
                    isItemManager = await _access.IsProjectManagerAsync(item.Id, pagedUserId, cancellationToken);
                    if (isItemManager)
                    {
                        isItemDepartmentDeputy = await _access.IsDepartmentDeputyHeadForProjectAsync(item.Id, pagedUserId, cancellationToken);
                    }
                }
            }

            var cappedProgress = projectsWithIncompleteTasks.Contains(item.Id)
                ? Math.Min(99, item.Progress)
                : item.Progress;

            enrichedItems.Add(item with
            {
                Progress = cappedProgress,
                IsOverdue = isOverdue,
                OverdueDays = overdueDays,
                AllowedActions = ProjectPolicy.GetAllowedActions(
                    parsedStatus,
                    _currentUser.IsAdmin,
                    isItemManager,
                    isDepartmentDeputy: isItemDepartmentDeputy)
            });
        }

        items = enrichedItems;

        return new ProjectPage
        {
            Items = items,
            TotalCount = totalCount,
            Page = query.Page,
            PageSize = query.PageSize
        };
    }

    // =========================================================
    // PROJECT STATISTICS
    // =========================================================

    public async Task<ProjectStatistics?> GetStatisticsAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        var project = await _access.ApplyScope(_db.Projects)
            .AsNoTracking()
            .FirstOrDefaultAsync(
                p => p.Id == projectId,
                cancellationToken);

        if (project is null)
            return null;

        var activeMembers = await _db.ProjectMembers
            .CountAsync(
                m => m.ProjectId == projectId && m.IsActive,
                cancellationToken);

        var totalMembers = activeMembers;

        var totalMilestones = await _db.ProjectMilestones
            .CountAsync(
                m => m.ProjectId == projectId,
                cancellationToken);

        var completedMilestones = await _db.ProjectMilestones
            .CountAsync(
                m => m.ProjectId == projectId &&
                     m.Status == MilestoneStatus.Completed,
                cancellationToken);

        var totalBoards = await _db.KanbanBoards
            .CountAsync(
                b => b.ProjectId == projectId,
                cancellationToken);

        var boardIds = await _db.KanbanBoards
            .Where(b => b.ProjectId == projectId)
            .Select(b => b.Id)
            .ToListAsync(cancellationToken);

        // Chỉ thống kê Leaf Task chưa bị archive và chưa bị xóa.
        var leafTasks = _db.TaskItems.Where(t =>
            boardIds.Contains(t.BoardId) &&
            !t.IsArchived &&
            !t.IsDeleted &&
            !_db.TaskItems.Any(child =>
                child.ParentTaskId == t.Id &&
                !child.IsArchived &&
                !child.IsDeleted));

        var totalTasks = await leafTasks.CountAsync(cancellationToken);

        var completedTasks = await leafTasks.CountAsync(
            t => t.Status == DomainTaskStatus.Done,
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

    // =========================================================
    // PROJECT PROGRESS
    // =========================================================

    public async Task<ProjectProgress?> GetProgressAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        var project = await _access.ApplyScope(_db.Projects)
            .AsNoTracking()
            .FirstOrDefaultAsync(
                p => p.Id == projectId,
                cancellationToken);

        if (project is null)
            return null;

        var boardIds = await _db.KanbanBoards
            .Where(b => b.ProjectId == projectId)
            .Select(b => b.Id)
            .ToListAsync(cancellationToken);

        // Chỉ lấy Leaf Task chưa archive và chưa soft delete.
        var tasks = await _db.TaskItems
            .AsNoTracking()
            .Where(t =>
                boardIds.Contains(t.BoardId) &&
                !t.IsArchived &&
                !t.IsDeleted &&
                !_db.TaskItems.Any(child =>
                    child.ParentTaskId == t.Id &&
                    !child.IsArchived &&
                    !child.IsDeleted))
            .Select(t => new
            {
                t.Status,
                t.Progress,
                t.DueDate
            })
            .ToListAsync(cancellationToken);

        var totalTasks = tasks.Count;

        var completedTasks = tasks.Count(
            t => t.Status == DomainTaskStatus.Done);

        var inProgressTasks = tasks.Count(
            t => t.Status == DomainTaskStatus.InProgress);

        var reviewTasks = tasks.Count(
            t => t.Status == DomainTaskStatus.Review);

        var todoTasks = tasks.Count(
            t => t.Status == DomainTaskStatus.Todo);

        var startOfTodayUtc = Domain.Common.VietnamTime.GetTodayUtc();
        var overdueTaskCount = tasks.Count(
            t => t.Status != DomainTaskStatus.Done &&
                 t.DueDate.HasValue &&
                 t.DueDate.Value < startOfTodayUtc);

        // 1A: Đếm tất cả công việc chưa Done (bao gồm cả công việc cha lẫn công việc lá) khớp 100% với CountIncompleteTasksAsync
        var incompleteTaskCount = await _db.TaskItems
            .AsNoTracking()
            .CountAsync(
                t => t.ProjectId == projectId &&
                     !t.IsDeleted &&
                     !t.IsArchived &&
                     t.Status != DomainTaskStatus.Done,
                cancellationToken);

        // Trung bình đồng đều tiến độ các công việc lá (không dùng StoryPoint).
        // 1A: Nếu dự án còn bất kỳ công việc nào chưa Done (kể cả công việc cha), tiến độ dự án tối đa 99%.
        var overallProgress = totalTasks > 0
            ? (int)Math.Round(
                tasks.Average(t => t.Progress),
                MidpointRounding.AwayFromZero)
            : 0;
        if ((completedTasks < totalTasks || incompleteTaskCount > 0) && overallProgress >= 100)
            overallProgress = 99;

        var milestones = await _db.ProjectMilestones
            .AsNoTracking()
            .Where(m => m.ProjectId == projectId)
            .ToListAsync(cancellationToken);

        var milestoneBreakdown = milestones
            .Select(m => new MilestoneProgress(
                m.Id,
                m.Title,
                m.Progress,
                m.Status.ToString(),
                m.DueDate))
            .ToList();

        return new ProjectProgress
        {
            ProjectId = project.Id,
            ProjectName = project.Name,
            OverallProgress = overallProgress,

            TotalTasks = totalTasks,
            CompletedTasks = completedTasks,
            InProgressTasks = inProgressTasks,
            ReviewTasks = reviewTasks,
            TodoTasks = todoTasks,
            IncompleteTaskCount = incompleteTaskCount,
            OverdueTaskCount = overdueTaskCount,

            TotalMilestones = milestones.Count,

            CompletedMilestones = milestones.Count(
                m => m.Status == MilestoneStatus.Completed),

            MilestoneBreakdown = milestoneBreakdown
        };
    }

    // =========================================================
    // PROJECT MEMBERS
    // =========================================================

    public async Task<List<ProjectMember>> GetMembersByProjectIdAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        return await _db.ProjectMembers
            .Where(x =>
                x.ProjectId == projectId &&
                x.IsActive)
            .Include(x => x.User)
                .ThenInclude(x => x.EmployeeProfile)
                    .ThenInclude(x => x.Department)
            .Include(x => x.User)
                .ThenInclude(x => x.UserRoles)
                    .ThenInclude(x => x.Role)
            .ToListAsync(cancellationToken);
    }

    public async Task<ProjectMember?> GetMemberAsync(
        Guid projectId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var relatedIds = await _db.EmployeeProfiles
            .AsNoTracking()
            .Where(e => e.UserId == userId || e.Id == userId)
            .Select(e => new { e.Id, e.UserId })
            .ToListAsync(cancellationToken);

        var candidateIds = new HashSet<Guid> { userId };
        foreach (var item in relatedIds)
        {
            if (item.Id != Guid.Empty) candidateIds.Add(item.Id);
            if (item.UserId != Guid.Empty) candidateIds.Add(item.UserId);
        }

        return await _db.ProjectMembers
            .Where(x => x.ProjectId == projectId && candidateIds.Contains(x.EmployeeId))
            .OrderByDescending(x => x.IsActive)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task AddMemberAsync(
        ProjectMember member,
        CancellationToken cancellationToken)
    {
        await _db.ProjectMembers.AddAsync(
            member,
            cancellationToken);
    }

    public async Task<bool> HasProjectsManagedByUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        return await _db.Projects.AnyAsync(
            p => p.ManagerId == userId,
            cancellationToken);
    }

    public async Task<int> CountAsync(
        CancellationToken cancellationToken)
    {
        return await _access.ApplyScope(_db.Projects)
            .CountAsync(cancellationToken);
    }
}