namespace EnterpriseTaskManagement.Application.DTOs;

public sealed class KanbanBoardSummaryDto
{
    public Guid Id { get; init; }

    public Guid ProjectId { get; init; }

    public string Name { get; init; } = default!;

    public string? Description { get; init; }

    public bool IsDefault { get; init; }

    public int ColumnCount { get; init; }

    public int TaskCount { get; init; }
}

