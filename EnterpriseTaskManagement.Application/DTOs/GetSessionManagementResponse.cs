namespace EnterpriseTaskManagement.Application.DTOs;
public sealed class GetSessionManagementResponse
{
    public IReadOnlyList<SessionManagementDto> Items { get; init; }
        = Array.Empty<SessionManagementDto>();

    public int Page { get; init; }

    public int PageSize { get; init; }

    public int TotalCount { get; init; }

    public int TotalPages { get; init; }
    public SessionSummaryDto Summary { get; init; } = new(0, 0, 0);
}

public sealed class SessionManagementDto
{
    public Guid Id { get; init; }

    public Guid UserId { get; init; }

    public string Username { get; init; } = string.Empty;

    public string IpAddress { get; init; } = string.Empty;

    public string UserAgent { get; init; } = string.Empty;

    public DateTime CreatedAt { get; init; }

    public DateTime LastActivityAt { get; init; }

    public DateTime ExpiredAt { get; init; }

    public bool IsRevoked { get; init; }

    public DateTime? RevokedAt { get; init; }

    public string? RevokedReason { get; init; }

    public bool IsActive { get; init; }
}