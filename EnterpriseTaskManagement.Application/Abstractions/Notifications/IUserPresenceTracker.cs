namespace EnterpriseTaskManagement.Application.Abstractions.Notifications;

public interface IUserPresenceTracker
{
    bool IsUserOnline(Guid userId);
}
