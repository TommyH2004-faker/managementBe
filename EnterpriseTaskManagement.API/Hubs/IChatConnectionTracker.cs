namespace EnterpriseTaskManagement.API.Hubs;

public interface IChatConnectionTracker
{
    void Add(Guid userId, string connectionId);
    void Remove(Guid userId, string connectionId);
    IReadOnlyCollection<string> GetConnections(Guid userId);
}

