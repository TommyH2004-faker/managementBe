using System.Reflection;
using EnterpriseTaskManagement.Application.Abstractions.Authentication;
using EnterpriseTaskManagement.Application.Abstractions.Notifications;
using EnterpriseTaskManagement.Application.Repositories;
using EnterpriseTaskManagement.Domain.Common.Results;
using EnterpriseTaskManagement.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace EnterpriseTaskManagement.API.Common.Realtime;

/// <summary>
/// Pipeline Behavior tự động phát sự kiện Realtime qua SignalR tới mọi người dùng đang cùng mở
/// một Project / Kanban Board / Task Modal ngay sau khi một Command thay đổi dữ liệu thành công.
/// </summary>
public sealed class ProjectRealtimeBroadcastBehavior<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    // Loại trừ các Command của module Chat / Auth / Organization không liên quan đến Project Board
    private static readonly HashSet<string> ExcludedCommands = new(StringComparer.Ordinal)
    {
        "SendMessageCommand",
        "CreateDirectCommand",
        "CreateGroupCommand",
        "ArchiveConversationCommand",
        "RestoreConversationCommand",
        "HideConversationCommand",
        "UnhideConversationCommand",
        "AddMembersCommand",
        "RemoveMemberCommand",
        "LeaveConversationCommand",
        "MarkReadCommand",
        "EditMessageCommand",
        "DeleteMessageCommand",
        "ReactMessageCommand",
        "UploadAttachmentCommand",
        "LoginCommand",
        "RefreshTokenCommand",
        "LogoutSingleDeviceCommand",
        "LogoutAllDevicesCommand",
        "ForgotPasswordCommand",
        "ChangePasswordCommand",
        "VerifyEmailCommand",
        "DraftProjectTaskCommand",
        "SummarizeTaskCommand"
    };

    private readonly ApplicationDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly IChatRepository _chatRepository;
    private readonly IProjectRealtimeNotifier _notifier;
    private readonly ILogger<ProjectRealtimeBroadcastBehavior<TRequest, TResponse>> _logger;

    public ProjectRealtimeBroadcastBehavior(
        ApplicationDbContext db,
        ICurrentUser currentUser,
        IChatRepository chatRepository,
        IProjectRealtimeNotifier notifier,
        ILogger<ProjectRealtimeBroadcastBehavior<TRequest, TResponse>> logger)
    {
        _db = db;
        _currentUser = currentUser;
        _chatRepository = chatRepository;
        _notifier = notifier;
        _logger = logger;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var requestType = request.GetType();
        var requestName = requestType.Name;

        // Chỉ lắng nghe các Command thay đổi dữ liệu (bỏ qua Query và các Command ngoài Project)
        if (!requestName.EndsWith("Command", StringComparison.Ordinal) ||
            ExcludedCommands.Contains(requestName) ||
            (requestName == "BreakdownTaskCommand" &&
             requestType.GetProperty("AutoApply")?.GetValue(request) is false) ||
            (requestType.Namespace?.Contains(".AIChat.", StringComparison.Ordinal) ?? false) ||
            (requestType.Namespace?.Contains(".ConversationChat.", StringComparison.Ordinal) ?? false) ||
            (requestType.Namespace?.Contains(".NotificationChat.", StringComparison.Ordinal) ?? false))
        {
            return await next();
        }

        // 1. Giải mã ngữ cảnh (ProjectId, BoardId, TaskId) TRƯỚC khi thực thi (để DeleteTask / DeleteComment vẫn giữ được ID dự án)
        var (projectId, boardId, taskId) = await ResolveContextBeforeExecutionAsync(
            request,
            requestType,
            requestName,
            cancellationToken);

        // 2. Thực thi Command Handler (bao gồm SaveChangesAsync xuống PostgreSQL)
        var response = await next();

        // 3. Chỉ phát sự kiện Realtime nếu nghiệp vụ thành công
        if (!IsSuccessResult(response))
        {
            return response;
        }

        try
        {
            // Trường hợp vừa tạo mới Project/Task/Board: trích xuất thêm ID từ kết quả trả về nếu trước đó chưa có
            if (!projectId.HasValue && requestName == "CreateProjectCommand")
            {
                projectId = TryExtractGuidFromResponse(response);
            }
            if (!taskId.HasValue && requestName == "CreateTaskCommand")
            {
                taskId = TryExtractGuidFromResponse(response);
            }
            if (!boardId.HasValue && requestName == "CreateBoardCommand")
            {
                boardId = TryExtractGuidFromResponse(response);
            }

            if (!projectId.HasValue || projectId.Value == Guid.Empty)
            {
                return response;
            }

            var actorUserId = _currentUser.UserId;
            string? actorName = null;
            if (actorUserId.HasValue && actorUserId.Value != Guid.Empty)
            {
                var names = await _chatRepository.GetUserNamesAsync(new[] { actorUserId.Value }, cancellationToken);
                names.TryGetValue(actorUserId.Value, out actorName);
            }

            var eventType = requestName.EndsWith("Command", StringComparison.Ordinal)
                ? requestName[..^"Command".Length]
                : requestName;

            await _notifier.NotifyProjectChangedAsync(
                new ProjectRealtimeEvent(
                    projectId.Value,
                    eventType,
                    boardId,
                    taskId,
                    actorUserId,
                    actorName,
                    DateTime.UtcNow),
                cancellationToken);

            // Nếu thay đổi ảnh hưởng tới danh sách tổng quan dự án (trang /projects), thông báo luôn cho trang danh sách
            if (requestName.Contains("Project", StringComparison.Ordinal) ||
                requestName is "CreateTaskCommand" or "DeleteTaskCommand" or "MoveTaskCommand" or "CreateBoardCommand")
            {
                await _notifier.NotifyProjectsListChangedAsync(
                    projectId.Value,
                    eventType,
                    actorUserId,
                    cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Non-fatal error while broadcasting project realtime event for {CommandName}",
                requestName);
        }

        return response;
    }

    private async Task<(Guid? ProjectId, Guid? BoardId, Guid? TaskId)> ResolveContextBeforeExecutionAsync(
        object request,
        Type requestType,
        string requestName,
        CancellationToken cancellationToken)
    {
        Guid? projectId = GetGuidProperty(request, requestType, "ProjectId");
        Guid? boardId = GetGuidProperty(request, requestType, "BoardId");
        Guid? taskId = GetGuidProperty(request, requestType, "TaskId");

        // Từ TaskId -> truy ra ProjectId & BoardId
        if (taskId.HasValue && taskId.Value != Guid.Empty && (!projectId.HasValue || !boardId.HasValue))
        {
            var taskInfo = await _db.TaskItems
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(t => t.Id == taskId.Value)
                .Select(t => new { t.ProjectId, t.BoardId })
                .FirstOrDefaultAsync(cancellationToken);

            if (taskInfo is not null)
            {
                projectId ??= taskInfo.ProjectId;
                boardId ??= taskInfo.BoardId;
            }
        }

        if (projectId.HasValue && projectId.Value != Guid.Empty)
        {
            return (projectId, boardId, taskId);
        }

        // Từ ChecklistId -> truy ra TaskId, ProjectId, BoardId
        var checklistId = GetGuidProperty(request, requestType, "ChecklistId")
            ?? (requestName.Contains("Checklist", StringComparison.OrdinalIgnoreCase) &&
                !requestName.Contains("ChecklistItem", StringComparison.OrdinalIgnoreCase)
                    ? GetGuidProperty(request, requestType, "Id")
                    : null);

        if (checklistId.HasValue && checklistId.Value != Guid.Empty)
        {
            var info = await (
                from c in _db.Checklists.AsNoTracking()
                join t in _db.TaskItems.IgnoreQueryFilters().AsNoTracking() on c.TaskId equals t.Id
                where c.Id == checklistId.Value
                select new { t.ProjectId, t.BoardId, TaskId = t.Id })
                .FirstOrDefaultAsync(cancellationToken);

            if (info is not null)
                return (info.ProjectId, info.BoardId, info.TaskId);
        }

        // Từ ChecklistItemId -> truy ra Checklist -> Task
        if (requestName.Contains("ChecklistItem", StringComparison.OrdinalIgnoreCase))
        {
            var itemId = GetGuidProperty(request, requestType, "ItemId")
                ?? GetGuidProperty(request, requestType, "ChecklistItemId")
                ?? GetGuidProperty(request, requestType, "Id");

            if (itemId.HasValue && itemId.Value != Guid.Empty)
            {
                var info = await (
                    from item in _db.ChecklistItems.AsNoTracking()
                    join c in _db.Checklists.AsNoTracking() on item.ChecklistId equals c.Id
                    join t in _db.TaskItems.IgnoreQueryFilters().AsNoTracking() on c.TaskId equals t.Id
                    where item.Id == itemId.Value
                    select new { t.ProjectId, t.BoardId, TaskId = t.Id })
                    .FirstOrDefaultAsync(cancellationToken);

                if (info is not null)
                    return (info.ProjectId, info.BoardId, info.TaskId);
            }
        }

        // Từ CommentId (UpdateComment / DeleteComment) -> truy ra Task
        if (requestName.Contains("Comment", StringComparison.OrdinalIgnoreCase))
        {
            var commentId = GetGuidProperty(request, requestType, "CommentId")
                ?? GetGuidProperty(request, requestType, "Id");

            if (commentId.HasValue && commentId.Value != Guid.Empty)
            {
                var info = await (
                    from cm in _db.TaskComments.AsNoTracking()
                    join t in _db.TaskItems.IgnoreQueryFilters().AsNoTracking() on cm.TaskId equals t.Id
                    where cm.Id == commentId.Value
                    select new { t.ProjectId, t.BoardId, TaskId = t.Id })
                    .FirstOrDefaultAsync(cancellationToken);

                if (info is not null)
                    return (info.ProjectId, info.BoardId, info.TaskId);
            }
        }

        // Từ LabelId (UpdateLabel / DeleteLabel) -> truy ra ProjectId
        if (requestName.Contains("Label", StringComparison.OrdinalIgnoreCase))
        {
            var labelId = GetGuidProperty(request, requestType, "LabelId")
                ?? GetGuidProperty(request, requestType, "Id");

            if (labelId.HasValue && labelId.Value != Guid.Empty)
            {
                var labelProjectId = await _db.Labels
                    .AsNoTracking()
                    .Where(l => l.Id == labelId.Value)
                    .Select(l => (Guid?)l.ProjectId)
                    .FirstOrDefaultAsync(cancellationToken);

                if (labelProjectId.HasValue)
                    return (labelProjectId, boardId, taskId);
            }
        }

        return (projectId, boardId, taskId);
    }

    private static Guid? GetGuidProperty(object instance, Type type, string propertyName)
    {
        var prop = type.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance);
        if (prop is null) return null;

        if (prop.PropertyType == typeof(Guid))
            return (Guid)prop.GetValue(instance)!;

        if (prop.PropertyType == typeof(Guid?))
            return (Guid?)prop.GetValue(instance);

        return null;
    }

    private static bool IsSuccessResult(TResponse response)
    {
        if (response is Result result)
            return result.IsSuccess;

        return false;
    }

    private static Guid? TryExtractGuidFromResponse(TResponse response)
    {
        if (response is null) return null;

        var valueProp = response.GetType().GetProperty("Value", BindingFlags.Public | BindingFlags.Instance);
        var val = valueProp?.GetValue(response);
        if (val is null) return null;

        if (val is Guid guidVal && guidVal != Guid.Empty)
            return guidVal;

        var idProp = val.GetType().GetProperty("Id", BindingFlags.Public | BindingFlags.Instance)
            ?? val.GetType().GetProperty("ProjectId", BindingFlags.Public | BindingFlags.Instance);

        if (idProp?.PropertyType == typeof(Guid))
        {
            var id = (Guid)idProp.GetValue(val)!;
            return id != Guid.Empty ? id : null;
        }

        return null;
    }
}

