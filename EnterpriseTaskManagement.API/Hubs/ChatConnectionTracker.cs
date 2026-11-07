using System.Collections.Concurrent;

namespace EnterpriseTaskManagement.API.Hubs;

public sealed class ChatConnectionTracker : IChatConnectionTracker
{
    private readonly ConcurrentDictionary<Guid, HashSet<string>> _connections = new();

    public void Add(Guid userId, string connectionId)
    {
        _connections.AddOrUpdate(
            userId,
            _ => new HashSet<string> { connectionId },
            (_, set) =>
            {
                lock (set)
                {
                    set.Add(connectionId);
                }
                return set;
            });
    }

    public void Remove(Guid userId, string connectionId)
    {
        if (_connections.TryGetValue(userId, out var set))
        {
            lock (set)
            {
                set.Remove(connectionId);
                if (set.Count == 0)
                {
                    _connections.TryRemove(userId, out _);
                }
            }
        }
    }

    public IReadOnlyCollection<string> GetConnections(Guid userId)
    {
        if (_connections.TryGetValue(userId, out var set))
        {
            lock (set)
            {
                return set.ToArray();
            }
        }
        return Array.Empty<string>();
    }
}

