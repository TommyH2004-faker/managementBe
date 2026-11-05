namespace EnterpriseTaskManagement.Application.DTOs;

public sealed record DashboardTaskPriorityDto(
    string Priority,
    int Count);