namespace EnterpriseTaskManagement.Application.Features.ActivityLogs.DTOs;

public sealed class ActivityLogListItemDto
{
    public Guid Id { get; init; }
    public DateTime CreatedAt { get; init; }
    public Guid ActorUserId { get; init; }
    public Guid? EmployeeId { get; init; }
    public string EmployeeName { get; init; } = string.Empty;
    public string? EmployeeCode { get; init; }
    public string? AvatarUrl { get; init; }
    public string ActivityType { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public Guid EntityId { get; init; }
    public Guid? CorrelationId { get; init; }
}

public sealed class ActivityLogPageDto
{
    public IReadOnlyList<ActivityLogListItemDto> Items { get; init; }
        = Array.Empty<ActivityLogListItemDto>();

    public int TotalCount { get; init; }
    public int TotalPages { get; init; }
}

public sealed class ActivityLogStatsDto
{
    public int Total { get; init; }
    public int Today { get; init; }

    public Dictionary<string, int> ByActivityType { get; init; }
        = new(StringComparer.OrdinalIgnoreCase);

    public int ActiveEmployeeCount { get; init; }
}

public sealed class ActivityEmployeeOptionDto
{
    public Guid Id { get; init; }
    public string FullName { get; init; } = string.Empty;
    public string? EmployeeCode { get; init; }
}

public sealed class ActivityLogFilterOptionsDto
{
    public IReadOnlyList<string> ActivityTypes { get; init; }
        = Array.Empty<string>();

    public IReadOnlyList<ActivityEmployeeOptionDto> Employees { get; init; }
        = Array.Empty<ActivityEmployeeOptionDto>();
}

public sealed class ActivityLogUnreadCountDto
{
    public int Count { get; init; }
    public DateTime? LatestCreatedAt { get; init; }
}