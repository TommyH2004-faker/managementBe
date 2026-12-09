
using EnterpriseTaskManagement.Application.Abstractions.Authorization;
using EnterpriseTaskManagement.Application.DTOs;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.PaginationPage;
using EnterpriseTaskManagement.Domain.Entities.TaskManagement;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.Infrastructure.Repositories;

public sealed class TaskAttachmentRepository
    : ITaskAttachmentRepository
{
    private readonly ApplicationDbContext _context;
    private readonly IProjectAccessService _projectAccess;

    public TaskAttachmentRepository(
        ApplicationDbContext context,
        IProjectAccessService projectAccess)
    {
        _context = context;
        _projectAccess = projectAccess;
    }

    public async Task<TaskAttachment?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken = default)
    {
        return await _context.TaskAttachments
            .FirstOrDefaultAsync(
                x => x.Id == id &&
                     !x.IsDeleted,
                cancellationToken);
    }

    public async Task<IReadOnlyList<TaskAttachment>>
        GetByTaskIdAsync(
            Guid taskId,
            CancellationToken cancellationToken = default)
    {
        return await _context.TaskAttachments
            .Where(x =>
                x.TaskId == taskId &&
                !x.IsDeleted)
            .OrderByDescending(x => x.UploadedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        TaskAttachment attachment,
        CancellationToken cancellationToken = default)
    {
        await _context.TaskAttachments.AddAsync(
            attachment,
            cancellationToken);
    }

    public async Task<long> GetTotalStorageByProjectIdAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        var taskIds = await _context.TaskItems
            .AsNoTracking()
            .Where(t => t.ProjectId == projectId && !t.IsDeleted)
            .Select(t => t.Id)
            .ToListAsync(cancellationToken);

        if (taskIds.Count == 0) return 0;

        return await _context.TaskAttachments
            .AsNoTracking()
            .Where(a => taskIds.Contains(a.TaskId) && !a.IsDeleted)
            .SumAsync(a => (long?)a.FileSize, cancellationToken) ?? 0;
    }
     public async Task<PagedList<TaskAttachmentResponse>> GetPagedAsync(
        AttachmentFilter f,
        CancellationToken cancellationToken = default)
    {
        // Data Scoping: chỉ hiển thị tệp đính kèm thuộc các dự án người dùng có quyền truy cập
        var scopedProjectIds = _projectAccess
            .ApplyScope(_context.Projects)
            .Select(project => project.Id);

        var scopedTaskIds = _context.TaskItems
            .AsNoTracking()
            .Where(t =>
                !t.IsDeleted &&
                scopedProjectIds.Contains(t.ProjectId) &&
                (!f.ProjectId.HasValue || t.ProjectId == f.ProjectId.Value))
            .Select(t => t.Id);

        var query = _context.TaskAttachments
            .AsNoTracking()
            .Where(a => !a.IsDeleted && scopedTaskIds.Contains(a.TaskId));
 
        if (!string.IsNullOrWhiteSpace(f.Keyword))
        {
            var kw = f.Keyword;
            // PostgreSQL không phân biệt hoa thường: EF.Functions.ILike(a.OriginalFileName, $"%{kw}%")
            query = query.Where(a => a.OriginalFileName.Contains(kw));
        }
 
        if (f.TaskId.HasValue)
            query = query.Where(a => a.TaskId == f.TaskId);
 
        if (f.UploadedBy.HasValue)
            query = query.Where(a => a.UploadedBy == f.UploadedBy);
 
        if (!string.IsNullOrWhiteSpace(f.ContentType))
        {
            var ct = f.ContentType;
            query = query.Where(a => a.ContentType.StartsWith(ct));
        }
 
        if (f.UploadedFrom.HasValue)
            query = query.Where(a => a.UploadedAt >= f.UploadedFrom);
 
        if (f.UploadedTo.HasValue)
            query = query.Where(a => a.UploadedAt <= f.UploadedTo);
 
        var totalCount = await query.CountAsync(cancellationToken);
 
        // Sort whitelist + ThenBy Id để phân trang ổn định
        query = (f.SortBy, f.Descending) switch
        {
            (AttachmentSortBy.OriginalFileName, true)  => query.OrderByDescending(a => a.OriginalFileName).ThenBy(a => a.Id),
            (AttachmentSortBy.OriginalFileName, false) => query.OrderBy(a => a.OriginalFileName).ThenBy(a => a.Id),
            (AttachmentSortBy.FileSize, true)          => query.OrderByDescending(a => a.FileSize).ThenBy(a => a.Id),
            (AttachmentSortBy.FileSize, false)         => query.OrderBy(a => a.FileSize).ThenBy(a => a.Id),
            (_, false)                                 => query.OrderBy(a => a.UploadedAt).ThenBy(a => a.Id),
            _                                          => query.OrderByDescending(a => a.UploadedAt).ThenBy(a => a.Id)
        };
 
        var rawItems = await query
            .Skip((f.PageNumber - 1) * f.PageSize)
            .Take(f.PageSize)
            .ToListAsync(cancellationToken);

        var pageTaskIds = rawItems.Select(a => a.TaskId).Distinct().ToList();
        var uploaderIds = rawItems.Select(a => a.UploadedBy).Distinct().ToList();

        var taskLookup = pageTaskIds.Count == 0
            ? new Dictionary<Guid, (string Title, Guid ProjectId)>()
            : await _context.TaskItems
                .AsNoTracking()
                .Where(t => pageTaskIds.Contains(t.Id))
                .Select(t => new { t.Id, t.Title, t.ProjectId })
                .ToDictionaryAsync(t => t.Id, t => (t.Title, t.ProjectId), cancellationToken);

        var pageProjectIds = taskLookup.Values.Select(v => v.ProjectId).Distinct().ToList();
        var projectLookup = pageProjectIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await _context.Projects
                .AsNoTracking()
                .Where(p => pageProjectIds.Contains(p.Id))
                .Select(p => new { p.Id, p.Name })
                .ToDictionaryAsync(p => p.Id, p => p.Name, cancellationToken);

        var uploaderNameLookup = new Dictionary<Guid, string>();
        if (uploaderIds.Count > 0)
        {
            var employees = await _context.EmployeeProfiles
                .AsNoTracking()
                .Where(e => uploaderIds.Contains(e.Id) || uploaderIds.Contains(e.UserId))
                .Select(e => new { e.Id, e.UserId, e.FullName })
                .ToListAsync(cancellationToken);

            foreach (var emp in employees)
            {
                if (!string.IsNullOrWhiteSpace(emp.FullName))
                {
                    uploaderNameLookup[emp.Id] = emp.FullName;
                    uploaderNameLookup[emp.UserId] = emp.FullName;
                }
            }

            var unresolvedIds = uploaderIds.Where(id => !uploaderNameLookup.ContainsKey(id)).ToList();
            if (unresolvedIds.Count > 0)
            {
                var users = await _context.Users
                    .AsNoTracking()
                    .Where(u => unresolvedIds.Contains(u.Id))
                    .Select(u => new { u.Id, u.FullName })
                    .ToListAsync(cancellationToken);

                foreach (var usr in users)
                {
                    if (!string.IsNullOrWhiteSpace(usr.FullName))
                    {
                        uploaderNameLookup[usr.Id] = usr.FullName;
                    }
                }
            }
        }

        var items = rawItems
            .Select(a =>
            {
                var hasTask = taskLookup.TryGetValue(a.TaskId, out var taskInfo);
                string? projectName = null;
                if (hasTask)
                {
                    projectLookup.TryGetValue(taskInfo.ProjectId, out projectName);
                }
                uploaderNameLookup.TryGetValue(a.UploadedBy, out var uploaderName);

                return new TaskAttachmentResponse(
                    a.Id,
                    a.TaskId,
                    a.FileName,
                    a.OriginalFileName,
                    a.FileUrl,
                    a.ContentType,
                    a.FileSize,
                    a.UploadedBy,
                    a.UploadedAt,
                    hasTask ? taskInfo.Title : null,
                    hasTask ? taskInfo.ProjectId : null,
                    projectName,
                    uploaderName);
            })
            .ToList();

        return PagedList<TaskAttachmentResponse>.Create(
            items, f.PageNumber, f.PageSize, totalCount);
    }
}
