using EnterpriseTaskManagement.Application.Abstractions.Notifications;

namespace EnterpriseTaskManagement.API.Hubs;

public sealed record UserPresenceDto(Guid UserId, bool IsOnline, DateTime? LastSeenAt);

public interface IChatConnectionTracker : IUserPresenceTracker
{
    /// <summary>
    /// Thêm connection. Trả về true nếu đây là kết nối đầu tiên của user (vừa online).
    /// </summary>
    bool Add(Guid userId, string connectionId);

    /// <summary>
    /// Xóa connection. Trả về true nếu đây là kết nối cuối cùng của user bị đóng (vừa offline).
    /// </summary>
    bool Remove(Guid userId, string connectionId);

    IReadOnlyCollection<string> GetConnections(Guid userId);

    DateTime? GetLastSeenAt(Guid userId);

    IReadOnlyCollection<Guid> GetOnlineUsers();

    IReadOnlyCollection<UserPresenceDto> GetAllPresences();

    /// <summary>
    /// Ghi nhận kết nối đang mở xem một Project / Kanban Board.
    /// </summary>
    void JoinProject(Guid projectId, Guid userId, string connectionId);

    /// <summary>
    /// Gỡ kết nối khỏi một Project / Kanban Board.
    /// </summary>
    void LeaveProject(Guid projectId, string connectionId);

    /// <summary>
    /// Gỡ kết nối khỏi tất cả các Project khi đóng tab/mất mạng và trả về danh sách ProjectId bị ảnh hưởng.
    /// </summary>
    IReadOnlyCollection<Guid> RemoveConnectionFromAllProjects(string connectionId);

    /// <summary>
    /// Lấy danh sách UserId duy nhất đang mở xem Project hiện tại.
    /// </summary>
    IReadOnlyCollection<Guid> GetProjectViewerUserIds(Guid projectId);
}
