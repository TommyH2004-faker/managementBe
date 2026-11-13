using System.Collections.Concurrent;

namespace EnterpriseTaskManagement.API.Hubs;

public sealed class ChatConnectionTracker : IChatConnectionTracker
{
    private readonly ConcurrentDictionary<Guid, HashSet<string>> _connections = new();
    private readonly ConcurrentDictionary<Guid, DateTime> _lastSeenAt = new();

    // projectId -> (connectionId -> userId)
    private readonly ConcurrentDictionary<Guid, ConcurrentDictionary<string, Guid>> _projectViewers = new();

    public bool Add(Guid userId, string connectionId)
    {
        var isFirstConnection = false;
        _connections.AddOrUpdate(
            userId,
            _ =>
            {
                isFirstConnection = true;
                return new HashSet<string> { connectionId };
            },
            (_, set) =>
            {
                lock (set)
                {
                    if (set.Count == 0)
                    {
                        isFirstConnection = true;
                    }
                    set.Add(connectionId);
                }
                return set;
            });

        if (isFirstConnection)
        {
            _lastSeenAt.TryRemove(userId, out _);
        }

        return isFirstConnection;
    }

    public bool Remove(Guid userId, string connectionId)
    {
        var isLastConnection = false;
        if (_connections.TryGetValue(userId, out var set))
        {
            lock (set)
            {
                set.Remove(connectionId);
                if (set.Count == 0)
                {
                    _connections.TryRemove(userId, out _);
                    isLastConnection = true;
                }
            }
        }

        if (isLastConnection)
        {
            _lastSeenAt[userId] = DateTime.UtcNow;
        }

        return isLastConnection;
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

    public bool IsUserOnline(Guid userId)
    {
        return _connections.ContainsKey(userId);
    }

    public DateTime? GetLastSeenAt(Guid userId)
    {
        if (_lastSeenAt.TryGetValue(userId, out var lastSeen))
        {
            return lastSeen;
        }
        return null;
    }

    public IReadOnlyCollection<Guid> GetOnlineUsers()
    {
        return _connections.Keys.ToArray();
    }

    public IReadOnlyCollection<UserPresenceDto> GetAllPresences()
    {
        var list = new List<UserPresenceDto>();
        foreach (var kvp in _connections)
        {
            list.Add(new UserPresenceDto(kvp.Key, true, null));
        }
        foreach (var kvp in _lastSeenAt)
        {
            if (!_connections.ContainsKey(kvp.Key))
            {
                list.Add(new UserPresenceDto(kvp.Key, false, kvp.Value));
            }
        }
        return list;
    }

    public void JoinProject(Guid projectId, Guid userId, string connectionId)
    {
        var map = _projectViewers.GetOrAdd(projectId, _ => new ConcurrentDictionary<string, Guid>());
        map[connectionId] = userId;
    }

    public void LeaveProject(Guid projectId, string connectionId)
    {
        if (_projectViewers.TryGetValue(projectId, out var map))
        {
            map.TryRemove(connectionId, out _);
            if (map.IsEmpty)
            {
                _projectViewers.TryRemove(projectId, out _);
            }
        }
    }

    public IReadOnlyCollection<Guid> RemoveConnectionFromAllProjects(string connectionId)
    {
        var affected = new List<Guid>();
        foreach (var kvp in _projectViewers)
        {
            if (kvp.Value.TryRemove(connectionId, out _))
            {
                affected.Add(kvp.Key);
                if (kvp.Value.IsEmpty)
                {
                    _projectViewers.TryRemove(kvp.Key, out _);
                }
            }
        }
        return affected;
    }

    public IReadOnlyCollection<Guid> GetProjectViewerUserIds(Guid projectId)
    {
        if (_projectViewers.TryGetValue(projectId, out var map))
        {
            return map.Values.Distinct().ToArray();
        }
        return Array.Empty<Guid>();
    }
}
